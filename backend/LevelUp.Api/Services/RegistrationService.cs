using LevelUp.Api.Common;
using LevelUp.Api.Dtos;
using LevelUp.Api.Models;
using LevelUp.Api.Services.Identity;
using LevelUp.Api.Services.Messaging;
using Microsoft.AspNetCore.Identity;

namespace LevelUp.Api.Services;

public interface IRegistrationService
{
    Task<RegisterResponse> RegisterAsync(RegisterRequest request);
    Task ConfirmAccountAsync(ConfirmAccountRequest request);
    Task ResendConfirmationAsync(ResendConfirmationRequest request);
}

/// <summary>
/// Oprettelse af en konto og bekræftelse af den med en kode via e-mail eller SMS.
/// Selve login ligger i LoginService.
/// </summary>
public class RegistrationService(
    UserManager<AppUser> userManager,
    IVerificationCodeSender codeSender,
    ILogger<RegistrationService> logger) : IRegistrationService
{
    public async Task<RegisterResponse> RegisterAsync(RegisterRequest request)
    {
        var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        var user = new AppUser
        {
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            PhoneNumber = phoneNumber,
            DisplayName = request.DisplayName.Trim(),
            TwoFactorEnabled = true,
            TwoFactorMethod = request.ConfirmationMethod,
            Settings = new UserSettings(),
            Character = new UserCharacter(),
        };

        var result = await userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            throw ToValidationException(result);
        }

        logger.LogInformation("Ny bruger {UserId} registreret", user.Id);

        await SendConfirmationCodeAsync(user, request.ConfirmationMethod);

        return new RegisterResponse(
            "Kontoen er oprettet. Indtast koden vi har sendt for at bekræfte den.",
            request.ConfirmationMethod,
            ContactMask.For(user, request.ConfirmationMethod));
    }

    public async Task ConfirmAccountAsync(ConfirmAccountRequest request)
    {
        // Samme fejlbesked uanset om brugeren findes - så man ikke kan gætte hvilke e-mails der er oprettet
        var user = await userManager.FindByEmailAsync(request.Email)
            ?? throw new RequestValidationException(nameof(request.Code), AuthErrors.InvalidCode);

        await userManager.EnsureNotLockedOutAsync(user);

        var result = request.Method == TwoFactorMethod.Sms
            ? user.PhoneNumber is null
                ? IdentityResult.Failed()
                : await userManager.ChangePhoneNumberAsync(user, user.PhoneNumber, request.Code)
            : await userManager.ConfirmEmailAsync(user, request.Code);

        if (!result.Succeeded)
        {
            await userManager.AccessFailedAsync(user);
            throw new RequestValidationException(nameof(request.Code), AuthErrors.InvalidCode);
        }

        await userManager.ResetAccessFailedCountAsync(user);
        logger.LogInformation("Bruger {UserId} bekræftede {Method}", user.Id, request.Method);
    }

    public async Task ResendConfirmationAsync(ResendConfirmationRequest request)
    {
        // Svarer altid OK, så man ikke kan bruge endpointet til at finde ud af hvilke e-mails der findes
        var user = await userManager.FindByEmailAsync(request.Email);

        if (user is null)
        {
            return;
        }

        var alreadyConfirmed = request.Method == TwoFactorMethod.Sms
            ? user.PhoneNumberConfirmed || user.PhoneNumber is null
            : user.EmailConfirmed;

        if (!alreadyConfirmed)
        {
            await SendConfirmationCodeAsync(user, request.Method);
        }
    }

    private async Task SendConfirmationCodeAsync(AppUser user, TwoFactorMethod method)
    {
        var code = method == TwoFactorMethod.Sms
            ? await userManager.GenerateChangePhoneNumberTokenAsync(user, user.PhoneNumber!)
            : await userManager.GenerateEmailConfirmationTokenAsync(user);

        await codeSender.SendAsync(user, method, CodePurpose.ConfirmAccount, code);
    }

    private static RequestValidationException ToValidationException(IdentityResult result)
    {
        var errors = result.Errors
            .GroupBy(e => e.Code switch
            {
                var c when c.StartsWith("Password") => "Password",
                var c when c.Contains("Email") || c.Contains("UserName") => "Email",
                _ => string.Empty,
            })
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).Distinct().ToArray());

        return new RequestValidationException(errors);
    }
}
