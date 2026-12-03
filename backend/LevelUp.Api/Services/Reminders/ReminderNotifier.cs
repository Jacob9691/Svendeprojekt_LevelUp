using LevelUp.Api.Common;
using LevelUp.Api.Models;
using LevelUp.Api.Services.Messaging;
using Microsoft.Extensions.Options;

namespace LevelUp.Api.Services.Reminders;

public interface IReminderNotifier
{
    /// <summary>Sender påmindelsen om opgaven via én kanal. Kaster en exception, hvis den ikke kan sendes.</summary>
    Task SendAsync(AppUser user, ReminderChannel channel, string taskTitle, DateTime start, DateTime now,
        bool isTest = false, CancellationToken cancellationToken = default);
}

/// <summary>Formulerer påmindelsen og sender den som e-mail eller SMS.</summary>
public class ReminderNotifier(IEmailSender emailSender, ISmsSender smsSender, IOptions<ReminderOptions> options)
    : IReminderNotifier
{
    public Task SendAsync(AppUser user, ReminderChannel channel, string taskTitle, DateTime start, DateTime now,
        bool isTest = false, CancellationToken cancellationToken = default)
    {
        var text = ReminderMessages.Text(user.DisplayName, taskTitle, start, now);
        if (isTest)
        {
            text = $"[Test] {text}";
        }

        if (channel == ReminderChannel.Sms)
        {
            return smsSender.SendAsync(user.PhoneNumber!, text, cancellationToken);
        }

        var subject = ReminderMessages.EmailSubject(taskTitle, start, now);
        var weekPlanUrl = $"{options.Value.FrontendUrl.TrimEnd('/')}/week-plan";
        return emailSender.SendAsync(user.Email!, isTest ? $"[Test] {subject}" : subject,
            ReminderMessages.EmailBody(text, weekPlanUrl), cancellationToken);
    }

    /// <summary>
    /// De kanaler brugeren vil have påmindelser på og kan modtage dem på: e-mail kræver en bekræftet
    /// e-mail, SMS et bekræftet telefonnummer.
    /// </summary>
    public static List<ReminderChannel> ChannelsFor(AppUser user, UserSettings settings)
    {
        var channels = new List<ReminderChannel>();

        if (settings.EmailEnabled && user.EmailConfirmed && !string.IsNullOrEmpty(user.Email))
        {
            channels.Add(ReminderChannel.Email);
        }

        if (settings.SmsEnabled && user.PhoneNumberConfirmed && !string.IsNullOrEmpty(user.PhoneNumber))
        {
            channels.Add(ReminderChannel.Sms);
        }

        return channels;
    }

    /// <summary>Brugerens tidszone, så "nu" kan sammenlignes med opgavernes lokale tidspunkter.</summary>
    public static TimeZoneInfo TimeZoneFor(UserSettings settings) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(settings.TimeZone, out var timeZone) ? timeZone : TimeZoneInfo.Local;
}
