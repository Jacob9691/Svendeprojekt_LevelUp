using LevelUp.Api.Common;
using LevelUp.Api.Data;
using LevelUp.Api.Dtos;
using LevelUp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LevelUp.Api.Services.Reminders;

public interface IReminderService
{
    /// <summary>Brugerens seneste påmindelser.</summary>
    Task<List<ReminderDto>> GetRecentAsync();

    /// <summary>Sender en påmindelse med det samme på brugerens kanaler, så de kan se, hvordan den ser ud.</summary>
    Task<MessageResponse> SendTestAsync();
}

public class ReminderService(
    AppDbContext db,
    ICurrentUserService currentUser,
    IReminderNotifier notifier,
    ILogger<ReminderService> logger) : IReminderService
{
    private const string TestTitle = "Testpåmindelse";
    private const int RecentCount = 10;

    public async Task<List<ReminderDto>> GetRecentAsync() =>
        await db.Reminders
            .Where(r => r.UserId == currentUser.UserId)
            .OrderByDescending(r => r.Id)
            .Take(RecentCount)
            .Select(r => new ReminderDto(
                r.Id,
                r.TaskId,
                r.Task != null ? r.Task.Title : TestTitle,
                r.ScheduledAt,
                r.Channel,
                r.Status,
                // Gemmes som UTC – markeres som UTC, så JSON får et "Z" og browseren viser den rigtige tid
                r.SentAt.HasValue ? DateTime.SpecifyKind(r.SentAt.Value, DateTimeKind.Utc) : null))
            .ToListAsync();

    public async Task<MessageResponse> SendTestAsync()
    {
        var user = await db.Users.SingleAsync(u => u.Id == currentUser.UserId);
        var settings = await db.UserSettings.SingleOrDefaultAsync(s => s.UserId == user.Id)
            ?? new UserSettings { UserId = user.Id };

        var channels = ReminderNotifier.ChannelsFor(user, settings);
        if (channels.Count == 0)
        {
            throw new BusinessRuleException(
                "Slå påmindelser på e-mail eller SMS til og gem, før du sender en test.", "remindersDisabled");
        }

        var utcNow = DateTime.UtcNow;
        var now = TimeZoneInfo.ConvertTimeFromUtc(utcNow, ReminderNotifier.TimeZoneFor(settings));

        // Brug brugerens næste opgave, så testen ligner en rigtig påmindelse. Ellers en opdigtet opgave.
        var nextTask = await db.Tasks
            .Where(t => t.UserId == user.Id && t.Status == TaskItemStatus.Pending && t.ScheduledStart > now)
            .OrderBy(t => t.ScheduledStart)
            .Select(t => new { t.Title, t.ScheduledStart })
            .FirstOrDefaultAsync();

        var title = nextTask?.Title ?? "Drik et glas vand";
        var start = nextTask?.ScheduledStart ?? now.AddMinutes(settings.ReminderMinutesBefore);

        var sent = new List<ReminderChannel>();
        foreach (var channel in channels)
        {
            var reminder = new Reminder
            {
                UserId = user.Id,
                ScheduledAt = now,
                Channel = channel,
                SentAt = utcNow,
            };

            try
            {
                await notifier.SendAsync(user, channel, title, start, now, isTest: true);
                reminder.Status = ReminderStatus.Sent;
                sent.Add(channel);
            }
            catch (Exception ex)
            {
                reminder.Status = ReminderStatus.Failed;
                logger.LogError(ex, "Testpåmindelse via {Channel} kunne ikke sendes", channel);
            }

            db.Reminders.Add(reminder);
        }

        await db.SaveChangesAsync();

        if (sent.Count == 0)
        {
            throw new BusinessRuleException("Påmindelsen kunne ikke sendes. Prøv igen om lidt.", "reminderFailed");
        }

        var via = string.Join(" og ", sent.Select(c => c == ReminderChannel.Sms ? "SMS" : "e-mail"));
        return new MessageResponse($"Testpåmindelsen er sendt via {via}.");
    }
}
