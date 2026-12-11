using LevelUp.Api.Common;
using LevelUp.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace LevelUp.Api.Services.Identity;

/// <summary>Fejlbeskeder der deles af registrering og login, så de altid er ens.</summary>
public static class AuthErrors
{
    public const string InvalidCode = "Koden er forkert eller udløbet.";
    public const string InvalidLogin = "Forkert e-mail eller adgangskode.";

    public static AccessDeniedException LockedOut() => new(
        "For mange forkerte forsøg. Kontoen er låst i et par minutter.", "lockedOut");
}

public static class UserManagerExtensions
{
    /// <summary>Kaster AuthErrors.LockedOut, hvis kontoen er låst efter for mange forkerte forsøg.</summary>
    public static async Task EnsureNotLockedOutAsync(this UserManager<AppUser> userManager, AppUser user)
    {
        if (await userManager.IsLockedOutAsync(user))
        {
            throw AuthErrors.LockedOut();
        }
    }
}

public static class ContactMask
{
    /// <summary>Viser kun en del af e-mail/telefonnummer, f.eks. "j***@hotmail.com" eller "****5678".</summary>
    public static string For(AppUser user, TwoFactorMethod method)
    {
        if (method == TwoFactorMethod.Sms)
        {
            var phone = user.PhoneNumber ?? string.Empty;
            return phone.Length <= 4 ? "****" : "****" + phone[^4..];
        }

        var email = user.Email ?? string.Empty;
        var at = email.IndexOf('@');
        return at <= 1 ? "***" + email[Math.Max(at, 0)..] : email[0] + "***" + email[at..];
    }
}
