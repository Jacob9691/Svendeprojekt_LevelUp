using LevelUp.Api.Models;

namespace LevelUp.Api.Services.Reminders;

/// <summary>Regel for hvilke kanaler en påmindelse må sendes på. Selve afsendelsen ligger i ReminderNotifier.</summary>
public static class ReminderChannels
{
    /// <summary>
    /// De kanaler brugeren vil have påmindelser på og kan modtage dem på: e-mail kræver en bekræftet
    /// e-mail, SMS et bekræftet telefonnummer.
    /// </summary>
    public static List<ReminderChannel> For(AppUser user, UserSettings settings)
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
}
