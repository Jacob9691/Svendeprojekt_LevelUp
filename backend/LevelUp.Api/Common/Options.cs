using System.ComponentModel.DataAnnotations;

namespace LevelUp.Api.Common;

/// <summary>Indstillinger for JWT. Sektionen "Jwt" i appsettings - SigningKey ligger i user-secrets.</summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    /// <summary>Hemmelig nøgle til at signere tokens. Mindst 32 tegn (256 bit).</summary>
    [Required, MinLength(32)]
    public string SigningKey { get; init; } = string.Empty;

    /// <summary>Access tokenet holdes kort, fordi det ikke kan trækkes tilbage. Det fornyes med refresh tokenet.</summary>
    [Range(1, 1440)]
    public int AccessTokenMinutes { get; init; } = 15;

    /// <summary>Hvor længe brugeren forbliver logget ind uden at bruge applikationen.</summary>
    [Range(1, 90)]
    public int RefreshTokenDays { get; init; } = 14;

    /// <summary>Hvor længe brugeren har til at indtaste 2FA-koden efter adgangskoden.</summary>
    [Range(1, 60)]
    public int TwoFactorTokenMinutes { get; init; } = 10;
}

/// <summary>Indstillinger for afsendelse af e-mails. Sektionen "Smtp" i appsettings.</summary>
public class SmtpOptions
{
    public const string SectionName = "Smtp";

    [Required]
    public string Host { get; init; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; init; } = 25;

    public bool EnableSsl { get; init; }
    public string? UserName { get; init; }
    public string? Password { get; init; }

    [Required, EmailAddress]
    public string FromAddress { get; init; } = string.Empty;

    public string FromName { get; init; } = "LevelUp";
}

/// <summary>Indstillinger for påmindelser. Sektionen "Reminders" i appsettings.</summary>
public class ReminderOptions
{
    public const string SectionName = "Reminders";

    /// <summary>Slå den automatiske afsendelse fra, f.eks. under test.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>Hvor tit der tjekkes for påmindelser, der skal sendes.</summary>
    [Range(10, 3600)]
    public int IntervalSeconds { get; init; } = 60;

    /// <summary>Adressen på frontenden, så e-mailen kan linke til ugeplanen.</summary>
    [Required, Url]
    public string FrontendUrl { get; init; } = "http://localhost:5173";
}
