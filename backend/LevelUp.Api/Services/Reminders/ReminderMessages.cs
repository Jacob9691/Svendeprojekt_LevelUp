using System.Globalization;

namespace LevelUp.Api.Services.Reminders;

/// <summary>
/// Teksterne i påmindelserne. Kravet er en humoristisk tone, så der vælges en tilfældig
/// tekst hver gang, så det ikke bliver den samme besked hver dag.
/// </summary>
public static class ReminderMessages
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");

    // {0} = navn, {1} = opgavens titel, {2} = hvornår (fx "om 30 minutter"), {3} = XP for opgaven
    private static readonly string[] Templates =
    [
        "Hey {0}! \"{1}\" starter {2}. Dit fremtidige jeg har allerede købt popcorn for at se dig klare den.",
        "Psst, {0} … \"{1}\" starter {2}. Der ligger {3} XP og venter, og de bliver ikke yngre.",
        "Dragen sover ikke, {0}! \"{1}\" starter {2}. Find sværdet frem.",
        "Breaking news: {0} skal i gang med \"{1}\" {2}. Eksperter forudser et level up.",
        "Sofaen har ringet. Den synes, I to skal holde en pause. \"{1}\" starter {2}.",
        "Din karakter keder sig, {0}. \"{1}\" starter {2}, og det er chancen for at give den lidt action.",
        "Dette er ikke en øvelse! \"{1}\" starter {2}. Gennemfør den og høst {3} XP.",
        "En vild opgave nærmer sig! \"{1}\" starter {2}. Du kan kæmpe eller … nej, du skal bare kæmpe.",
    ];

    private static readonly string[] SignOffs =
    [
        "Hilsen dit personlige heppekor, LevelUp",
        "Med venlig hilsen LevelUp (som tror på dig, også om mandagen)",
        "Vi ses i ugeplanen! LevelUp",
    ];

    /// <summary>Selve påmindelsen, bruges som SMS og som første linje i e-mailen.</summary>
    public static string Text(string displayName, string taskTitle, DateTime start, DateTime now) =>
        string.Format(Pick(Templates), displayName, taskTitle, DescribeStart(start, now), Rewards.TaskXp);

    public static string EmailSubject(string taskTitle, DateTime start, DateTime now) =>
        $"Påmindelse: \"{taskTitle}\" starter {DescribeStart(start, now)}";

    public static string EmailBody(string text, string weekPlanUrl) =>
        $"{text}\n\nSe din ugeplan: {weekPlanUrl}\n\n{Pick(SignOffs)}\n\n" +
        "Du får denne mail, fordi du har slået påmindelser til. Du kan slå dem fra under Profil.";

    /// <summary>"om 25 minutter", "i dag kl. 14:00", "i morgen kl. 09:00" eller "fredag kl. 10:30".</summary>
    public static string DescribeStart(DateTime start, DateTime now)
    {
        var minutes = (int)Math.Ceiling((start - now).TotalMinutes);
        var time = start.ToString("HH:mm", Danish);

        if (minutes <= 1) return "om et øjeblik";
        if (minutes < 60) return $"om {minutes} minutter";
        if (start.Date == now.Date) return $"i dag kl. {time}";
        if (start.Date == now.Date.AddDays(1)) return $"i morgen kl. {time}";
        return $"{start.ToString("dddd", Danish)} kl. {time}";
    }

    private static string Pick(string[] options) => options[Random.Shared.Next(options.Length)];
}
