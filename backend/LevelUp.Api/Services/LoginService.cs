using LevelUp.Api.Common;
using LevelUp.Api.Dtos;
using LevelUp.Api.Models;
using LevelUp.Api.Services.Identity;
using LevelUp.Api.Services.Messaging;
using Microsoft.AspNetCore.Identity;

namespace LevelUp.Api.Services;

/// <summary>Access tokenet sendes i svaret, refresh tokenet lægges i en HttpOnly-cookie af controlleren.</summary>
public record AuthResult(AuthResponse Response, IssuedRefreshToken RefreshToken);

public interface ILoginService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
    Task<AuthResult> VerifyTwoFactorAsync(VerifyTwoFactorRequest request);
    Task<LoginResponse> ResendTwoFactorAsync(ResendTwoFactorRequest request);
    Task<AuthResult> RefreshAsync(string? refreshToken);
    Task LogoutAsync(string? refreshToken);
}

/// <summary>
/// Login i to trin:
/// 1) e-mail + adgangskode → engangskode sendes, og der returneres et kortlivet 2FA-token
/// 2) 2FA-token + engangskode → JWT access token og refresh token
/// Access tokenet udløber hurtigt og fornyes med refresh tokenet, så brugeren forbliver logget ind.
/// Oprettelse og bekræftelse af kontoen ligger i RegistrationService.
/// </summary>
public class LoginService(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    IJwtTokenService jwtTokenService,
    IRefreshTokenService refreshTokenService,
    IVerificationCodeSender codeSender,
    ILogger<LoginService> logger) : ILoginService
{
    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email)
            ?? throw new AuthenticationFailedException(AuthErrors.InvalidLogin);

        // Tjekker lockout, om kontoen er bekræftet, og adgangskoden. Tæller forkerte forsøg op.
        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            throw AuthErrors.LockedOut();
        }

        if (result.IsNotAllowed)
        {
            // Afslør kun at kontoen mangler bekræftelse, hvis adgangskoden er rigtig
            if (!await userManager.CheckPasswordAsync(user, request.Password))
            {
                throw new AuthenticationFailedException(AuthErrors.InvalidLogin);
            }

            throw new AccessDeniedException(
                "Kontoen er ikke bekræftet endnu. Indtast koden vi har sendt, eller bed om en ny.",
                "accountNotConfirmed");
        }

        if (!result.Succeeded)
        {
            throw new AuthenticationFailedException(AuthErrors.InvalidLogin);
        }

        return await SendLoginCodeAsync(user);
    }

    public async Task<AuthResult> VerifyTwoFactorAsync(VerifyTwoFactorRequest request)
    {
        var user = await GetUserFromTwoFactorTokenAsync(request.TwoFactorToken);

        await userManager.EnsureNotLockedOutAsync(user);

        var provider = ToTokenProvider(ResolveTwoFactorMethod(user));
        var valid = await userManager.VerifyTwoFactorTokenAsync(user, provider, request.Code);

        if (!valid)
        {
            await userManager.AccessFailedAsync(user);
            throw new AuthenticationFailedException(AuthErrors.InvalidCode, "invalidCode");
        }

        await userManager.ResetAccessFailedCountAsync(user);
        logger.LogInformation("Bruger {UserId} loggede ind", user.Id);

        return CreateResult(user, await refreshTokenService.CreateAsync(user.Id));
    }

    public async Task<LoginResponse> ResendTwoFactorAsync(ResendTwoFactorRequest request)
    {
        var user = await GetUserFromTwoFactorTokenAsync(request.TwoFactorToken);

        await userManager.EnsureNotLockedOutAsync(user);

        return await SendLoginCodeAsync(user);
    }

    public async Task<AuthResult> RefreshAsync(string? refreshToken)
    {
        var (user, nextToken) = await refreshTokenService.RotateAsync(refreshToken);

        // En låst konto må ikke få nye access tokens
        await userManager.EnsureNotLockedOutAsync(user);

        return CreateResult(user, nextToken);
    }

    public Task LogoutAsync(string? refreshToken) => refreshTokenService.RevokeAsync(refreshToken);

    private AuthResult CreateResult(AppUser user, IssuedRefreshToken refreshToken)
    {
        var accessToken = jwtTokenService.CreateAccessToken(user);
        var response = new AuthResponse(
            accessToken.Token,
            accessToken.ExpiresAt,
            new AuthUserDto(user.Id, user.Email!, user.DisplayName));

        return new AuthResult(response, refreshToken);
    }

    private async Task<LoginResponse> SendLoginCodeAsync(AppUser user)
    {
        var method = ResolveTwoFactorMethod(user);
        var code = await userManager.GenerateTwoFactorTokenAsync(user, ToTokenProvider(method));

        await codeSender.SendAsync(user, method, CodePurpose.Login, code);

        return new LoginResponse(jwtTokenService.CreateTwoFactorToken(user), method, ContactMask.For(user, method));
    }

    private async Task<AppUser> GetUserFromTwoFactorTokenAsync(string twoFactorToken)
    {
        var userId = await jwtTokenService.ValidateTwoFactorTokenAsync(twoFactorToken)
            ?? throw new AuthenticationFailedException(
                "Login-sessionen er udløbet. Log ind med e-mail og adgangskode igen.", "twoFactorTokenExpired");

        return await userManager.FindByIdAsync(userId.ToString())
            ?? throw new AuthenticationFailedException(AuthErrors.InvalidLogin);
    }

    /// <summary>
    /// Bruger den valgte 2FA-metode, men falder tilbage til den anden kanal,
    /// hvis den valgte ikke er bekræftet (f.eks. SMS valgt men telefonnummer ikke bekræftet).
    /// </summary>
    private static TwoFactorMethod ResolveTwoFactorMethod(AppUser user) =>
        user.TwoFactorMethod switch
        {
            TwoFactorMethod.Sms when user.PhoneNumberConfirmed => TwoFactorMethod.Sms,
            TwoFactorMethod.Email when !user.EmailConfirmed && user.PhoneNumberConfirmed => TwoFactorMethod.Sms,
            _ => TwoFactorMethod.Email,
        };

    private static string ToTokenProvider(TwoFactorMethod method) =>
        method == TwoFactorMethod.Sms ? TokenOptions.DefaultPhoneProvider : TokenOptions.DefaultEmailProvider;
}
