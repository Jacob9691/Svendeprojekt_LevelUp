using LevelUp.Api.Models;

namespace LevelUp.Api.Services;

/// <summary>
/// Opgavernes tidspunkter gemmes som lokal tid. Her omregnes "nu" til brugerens tidszone, så de kan
/// sammenlignes. Bruges af både onboarding og påmindelser.
/// </summary>
public static class UserTimeZone
{
    public static TimeZoneInfo For(UserSettings settings) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(settings.TimeZone, out var timeZone) ? timeZone : TimeZoneInfo.Local;

    /// <summary>Tidspunktet utcNow i brugerens tidszone.</summary>
    public static DateTime LocalNow(UserSettings settings, DateTime utcNow) =>
        TimeZoneInfo.ConvertTimeFromUtc(utcNow, For(settings));
}
