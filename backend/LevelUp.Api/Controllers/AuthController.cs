using LevelUp.Api.Common;
using LevelUp.Api.Dtos;
using LevelUp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LevelUp.Api.Controllers;

/// <summary>
/// Registrering og login. Alle endpoints er åbne, men begrænset til et antal kald pr. minut
/// for at gøre det svært at gætte adgangskoder og koder.
/// </summary>
[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public class AuthController(IRegistrationService registrationService, ILoginService loginService) : ControllerBase
{
    /// <summary>Opretter en konto og sender en bekræftelseskode via e-mail eller SMS.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<RegisterResponse>> Register(RegisterRequest request) =>
        await registrationService.RegisterAsync(request);

    /// <summary>Bekræfter kontoen med koden fra e-mail eller SMS.</summary>
    [HttpPost("confirm")]
    public async Task<ActionResult<MessageResponse>> Confirm(ConfirmAccountRequest request)
    {
        await registrationService.ConfirmAccountAsync(request);
        return new MessageResponse("Kontoen er bekræftet. Du kan nu logge ind.");
    }

    /// <summary>Sender en ny bekræftelseskode. Svarer altid OK, også hvis e-mailen ikke findes.</summary>
    [HttpPost("confirm/resend")]
    public async Task<ActionResult<MessageResponse>> ResendConfirmation(ResendConfirmationRequest request)
    {
        await registrationService.ResendConfirmationAsync(request);
        return new MessageResponse("Hvis kontoen findes og ikke er bekræftet, er der sendt en ny kode.");
    }

    /// <summary>Trin 1: tjekker e-mail og adgangskode og sender en engangskode (2FA).</summary>
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request) =>
        await loginService.LoginAsync(request);

    /// <summary>
    /// Trin 2: tjekker engangskoden og returnerer et JWT access token.
    /// Refresh tokenet lægges i en HttpOnly-cookie, som JavaScript ikke kan læse.
    /// </summary>
    [HttpPost("login/2fa")]
    public async Task<ActionResult<AuthResponse>> VerifyTwoFactor(VerifyTwoFactorRequest request) =>
        WithRefreshCookie(await loginService.VerifyTwoFactorAsync(request));

    /// <summary>
    /// Giver et nyt access token ud fra refresh-cookien og udskifter cookien med en ny.
    /// Frontenden kalder det ved genindlæsning, og når access tokenet er ved at udløbe.
    /// </summary>
    [HttpPost("refresh")]
    [DisableRateLimiting] // Kaldes ved hver sideindlæsning. Tokenet er tilfældigt og kan ikke gættes.
    public async Task<ActionResult<AuthResponse>> Refresh()
    {
        try
        {
            return WithRefreshCookie(await loginService.RefreshAsync(Request.Cookies[RefreshCookieName]));
        }
        catch (ApiException)
        {
            Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions());
            throw;
        }
    }

    /// <summary>Logger ud: gør refresh tokenet ugyldigt og sletter cookien.</summary>
    [HttpPost("logout")]
    [DisableRateLimiting]
    public async Task<IActionResult> Logout()
    {
        await loginService.LogoutAsync(Request.Cookies[RefreshCookieName]);
        Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions());
        return NoContent();
    }

    /// <summary>Sender en ny engangskode til login.</summary>
    [HttpPost("login/2fa/resend")]
    public async Task<ActionResult<LoginResponse>> ResendTwoFactor(ResendTwoFactorRequest request) =>
        await loginService.ResendTwoFactorAsync(request);

    private const string RefreshCookieName = "levelup_refresh";

    private AuthResponse WithRefreshCookie(AuthResult result)
    {
        Response.Cookies.Append(
            RefreshCookieName,
            result.RefreshToken.Token,
            RefreshCookieOptions(result.RefreshToken.ExpiresAt));

        return result.Response;
    }

    /// <summary>
    /// HttpOnly: JavaScript kan ikke læse cookien, så den kan ikke stjæles med XSS.
    /// SameSite=Strict: browseren sender den ikke med kald fra andre sider (CSRF).
    /// Path: sendes kun med til /api/auth og ikke med alle andre kald.
    /// </summary>
    private CookieOptions RefreshCookieOptions(DateTime? expiresAt = null) => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = "/api/auth",
        Expires = expiresAt,
    };
}

public static class RateLimitPolicies
{
    public const string Auth = "auth";
}
