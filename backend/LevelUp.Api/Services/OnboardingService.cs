using LevelUp.Api.Common;
using LevelUp.Api.Data;
using LevelUp.Api.Dtos;
using LevelUp.Api.Models;
using LevelUp.Api.Services.Reminders;
using Microsoft.EntityFrameworkCore;

namespace LevelUp.Api.Services;

public interface IOnboardingService
{
    /// <summary>Gemmer valgene, lægger opgaverne i kalenderen og markerer onboarding som gennemført.</summary>
    Task<OnboardingResponse> CompleteAsync(OnboardingRequest request);

    /// <summary>Brugeren vil selv sætte ugeplanen op - send dem ikke til onboarding igen.</summary>
    Task SkipAsync();
}

public class OnboardingService(AppDbContext db, ICurrentUserService currentUser) : IOnboardingService
{
    /// <summary>Loft over hvor mange opgaver onboarding må oprette i alt.</summary>
    private const int MaxTasks = 300;

    public async Task<OnboardingResponse> CompleteAsync(OnboardingRequest request)
    {
        var user = await db.Users.SingleAsync(u => u.Id == currentUser.UserId);
        var settings = await db.UserSettings.SingleOrDefaultAsync(s => s.UserId == user.Id);

        if (settings is null)
        {
            settings = new UserSettings { UserId = user.Id };
            db.UserSettings.Add(settings);
        }

        if (request.SmsReminders && !user.PhoneNumberConfirmed)
        {
            throw new BusinessRuleException(
                "Du skal bekræfte dit telefonnummer, før du kan få påmindelser på SMS.", "phoneNotConfirmed");
        }

        // Påmindelser
        settings.EmailEnabled = request.EmailReminders;
        settings.SmsEnabled = request.SmsReminders;
        settings.ReminderMinutesBefore = request.ReminderMinutesBefore;

        // Hvornår brugeren har tid - erstatter tidligere valg, hvis onboarding køres igen
        db.WeeklyAvailability.RemoveRange(db.WeeklyAvailability.Where(a => a.UserId == user.Id));
        db.WeeklyAvailability.AddRange(request.Availability
            .DistinctBy(a => (a.Day, a.StartTime, a.EndTime))
            .Select(a => new WeeklyAvailability
            {
                UserId = user.Id,
                DayOfWeek = a.Day,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
            }));

        // Opgaverne lægges ind fra i dag og de næste uger. Tidspunkter der allerede er passeret i dag springes over.
        var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ReminderNotifier.TimeZoneFor(settings));
        var tasks = request.Tasks.SelectMany(template => CreateSeries(user.Id, template, now, request.Weeks)).ToList();

        if (tasks.Count > MaxTasks)
        {
            throw new RequestValidationException(nameof(request.Tasks),
                $"Det bliver {tasks.Count} opgaver. Vælg færre opgaver eller uger (højst {MaxTasks}).");
        }

        db.Tasks.AddRange(tasks);
        user.OnboardingCompletedAt = DateTime.UtcNow;

        // Én SaveChanges = én transaktion, så enten gemmes alt eller intet
        await db.SaveChangesAsync();

        return new OnboardingResponse(tasks.Count, tasks.Count > 0 ? tasks.Min(t => t.ScheduledStart) : null);
    }

    public async Task SkipAsync()
    {
        var user = await db.Users.SingleAsync(u => u.Id == currentUser.UserId);
        user.OnboardingCompletedAt ??= DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Én opgave for hver valgt ugedag i perioden. Alle gentagelser deler et SeriesId,
    /// så de vises med ↻ i kalenderen og kan slettes samlet ("denne og fremtidige").
    /// </summary>
    private static List<TaskItem> CreateSeries(int userId, OnboardingTaskRequest template, DateTime now, int weeks)
    {
        var days = template.Days.ToHashSet();
        var title = template.Title.Trim();
        var duration = TimeSpan.FromMinutes(template.DurationMinutes);

        var starts = Enumerable.Range(0, weeks * 7)
            .Select(offset => DateOnly.FromDateTime(now).AddDays(offset))
            .Where(date => days.Contains(date.DayOfWeek))
            .Select(date => date.ToDateTime(template.StartTime))
            .Where(start => start > now)
            .ToList();

        var seriesId = starts.Count > 1 ? Guid.NewGuid() : (Guid?)null;

        return starts
            .Select(start => new TaskItem
            {
                UserId = userId,
                Title = title,
                ScheduledStart = start,
                ScheduledEnd = start + duration,
                SeriesId = seriesId,
            })
            .ToList();
    }
}
