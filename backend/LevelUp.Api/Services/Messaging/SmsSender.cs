using System.Net.Mail;
using LevelUp.Api.Common;
using Microsoft.Extensions.Options;

namespace LevelUp.Api.Services.Messaging;

public interface ISmsSender
{
    Task SendAsync(string phoneNumber, string message, CancellationToken cancellationToken = default);
}

/// <summary>
/// Midlertidig SMS-afsender der skriver beskeden i loggen i stedet for at sende den.
/// Erstattes af en rigtig SMS-udbyder (f.eks. Twilio), hvis SMS skal virke i produktion.
/// </summary>
public class LoggingSmsSender(ILogger<LoggingSmsSender> logger) : ISmsSender
{
    public Task SendAsync(string phoneNumber, string message, CancellationToken cancellationToken = default)
    {
        logger.LogWarning("[SMS til {PhoneNumber}] {Message}", phoneNumber, message);
        return Task.CompletedTask;
    }
}

/// <summary>
/// SMS-afsender til udvikling: hver SMS sendes som en e-mail til Mailpit, så den kan læses på
/// http://localhost:8025 ligesom e-mails. Mailene får tagget "SMS" (X-Tags), så de kan filtreres for sig.
/// Slås til med Sms:SendToMailpit i appsettings.Development.json.
/// </summary>
public class MailpitSmsSender(IOptions<SmtpOptions> options, ILogger<MailpitSmsSender> logger) : ISmsSender
{
    private readonly SmtpOptions _smtp = options.Value;

    public async Task SendAsync(string phoneNumber, string message, CancellationToken cancellationToken = default)
    {
        // Telefonnummeret bliver modtageradressen, så Mailpit kan søge på det (to:4511223344)
        var digits = new string(phoneNumber.Where(char.IsDigit).ToArray());

        using var mail = new MailMessage
        {
            From = new MailAddress("sms@levelup.local", "LevelUp SMS"),
            Subject = $"SMS til {phoneNumber}",
            Body = message,
            IsBodyHtml = false,
        };
        mail.To.Add(new MailAddress($"{digits}@sms.levelup.local", phoneNumber));
        mail.Headers.Add("X-Tags", "SMS");

        using var client = new SmtpClient(_smtp.Host, _smtp.Port) { EnableSsl = _smtp.EnableSsl };
        await client.SendMailAsync(mail, cancellationToken);

        logger.LogInformation("[SMS til {PhoneNumber}] sendt til Mailpit", phoneNumber);
    }
}
