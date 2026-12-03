using LevelUp.Api.Data;
using LevelUp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LevelUp.Api.Services.Reminders;

public interface IReminderDispatcher
{
    /// <summary>Sender de påmindelser, der skal sendes nu. Returnerer hvor mange der blev sendt.</summary>
    Task<int> SendDueRemindersAsync(DateTime utcNow, CancellationToken cancellationToken = default);
}

/// <summary>
/// Finder opgaver, hvor tidspunktet for påmindelsen er nået, og sender dem. Kaldes hvert minut af
/// <see cref="ReminderBackgroundService"/>.
///
/// En påmindelse skal sendes, når: opgaven ikke er gennemført, start − brugerens "minutter før" er passeret,
/// og opgaven ikke er startet endnu. Hver afsendelse gemmes i tabellen reminder, så den samme påmindelse
/// ikke sendes to gange. Flyttes opgaven, ændres tidspunktet, og der sendes en ny.
/// </summary>
public class ReminderDispatcher(AppDbContext db, IReminderNotifier notifier, ILogger<ReminderDispatcher> logger)
    : IReminderDispatcher
{
    /// <summary>Det længste man kan vælge i indstillingerne (1 døgn).</summary>
    private const int MaxMinutesBefore = 1440;

    public async Task<int> SendDueRemindersAsync(DateTime utcNow, CancellationToken cancellationToken = default)
    {
        // Opgavernes tider er lokale (uden tidszone). Ingen tidszone ligger mere end 14 timer fra UTC,
        // så dette vindue fanger alle opgaver, der kan være aktuelle. Det præcise tjek sker nedenfor.
        var windowStart = utcNow.AddHours(-14);
        var windowEnd = utcNow.AddHours(14).AddMinutes(MaxMinutesBefore);

        var candidates = await (
                from task in db.Tasks
                join settings in db.UserSettings on task.UserId equals settings.UserId
                where task.Status == TaskItemStatus.Pending
                      && (settings.EmailEnabled || settings.SmsEnabled)
                      && task.ScheduledStart > windowStart && task.ScheduledStart <= windowEnd
                select new { Task = task, Settings = settings, User = task.User! })
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            return 0;
        }

        var taskIds = candidates.Select(c => c.Task.Id).ToList();
        var alreadySent = (await db.Reminders
                .Where(r => r.TaskId != null && taskIds.Contains(r.TaskId.Value))
                .Select(r => new { TaskId = r.TaskId!.Value, r.Channel, r.ScheduledAt })
                .ToListAsync(cancellationToken))
            .Select(r => (r.TaskId, r.Channel, r.ScheduledAt))
            .ToHashSet();

        var sentCount = 0;

        foreach (var (task, settings, user) in candidates.Select(c => (c.Task, c.Settings, c.User)))
        {
            var now = TimeZoneInfo.ConvertTimeFromUtc(utcNow, ReminderNotifier.TimeZoneFor(settings));
            var remindAt = task.ScheduledStart.AddMinutes(-settings.ReminderMinutesBefore);

            if (remindAt > now || task.ScheduledStart <= now)
            {
                continue; // For tidligt, eller opgaven er allerede startet
            }

            foreach (var channel in ReminderNotifier.ChannelsFor(user, settings))
            {
                if (alreadySent.Contains((task.Id, channel, remindAt)))
                {
                    continue;
                }

                var reminder = new Reminder
                {
                    UserId = user.Id,
                    TaskId = task.Id,
                    ScheduledAt = remindAt,
                    Channel = channel,
                    SentAt = utcNow,
                };

                try
                {
                    await notifier.SendAsync(user, channel, task.Title, task.ScheduledStart, now,
                        cancellationToken: cancellationToken);
                    reminder.Status = ReminderStatus.Sent;
                    sentCount++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Gemmes som fejlet, så brugeren ikke får den samme påmindelse igen og igen
                    reminder.Status = ReminderStatus.Failed;
                    logger.LogError(ex, "Påmindelse om opgave {TaskId} via {Channel} kunne ikke sendes", task.Id, channel);
                }

                db.Reminders.Add(reminder);
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        return sentCount;
    }
}
