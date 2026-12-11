using LevelUp.Api.Common;
using LevelUp.Api.Dtos;
using LevelUp.Api.Services;

namespace LevelUp.Tests;

public class LoginTests : TestBase
{
    [Fact]
    public async Task ValidPasswordAndCode_ReturnsToken()
    {
        await CreateUserAsync("test1@test.dk", "Test1");
        var auth = Get<ILoginService>();

        var login = await auth.LoginAsync(new LoginRequest { Email = "test1@test.dk", Password = Password });
        var result = await auth.VerifyTwoFactorAsync(new VerifyTwoFactorRequest
        {
            TwoFactorToken = login.TwoFactorToken,
            Code = Codes.LastCode!,
        });

        Assert.False(string.IsNullOrEmpty(result.Response.AccessToken));
        Assert.False(string.IsNullOrEmpty(result.RefreshToken.Token));
        Assert.Equal("Test1", result.Response.User.DisplayName);
    }

    [Fact]
    public async Task WrongPassword_IsRejected()
    {
        await CreateUserAsync("test1@test.dk", "Test1");

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            Get<ILoginService>().LoginAsync(new LoginRequest { Email = "test1@test.dk", Password = "Forkert123" }));
    }

    [Fact]
    public async Task RefreshToken_GivesNewTokens_AndCanOnlyBeUsedOnce()
    {
        var first = await LogInWithCodeAsync();
        var auth = Get<ILoginService>();

        var refreshed = await auth.RefreshAsync(first.RefreshToken.Token);

        Assert.False(string.IsNullOrEmpty(refreshed.Response.AccessToken));
        Assert.NotEqual(first.RefreshToken.Token, refreshed.RefreshToken.Token);
        await Assert.ThrowsAsync<AuthenticationFailedException>(() => auth.RefreshAsync(first.RefreshToken.Token));
    }

    [Fact]
    public async Task ReusedRefreshToken_LogsOutAllSessions()
    {
        var first = await LogInWithCodeAsync();
        var auth = Get<ILoginService>();
        var second = await auth.RefreshAsync(first.RefreshToken.Token);

        // Lader som om det første token blev brugt for et minut siden, og nu sendes igen (fx stjålet)
        var used = Db.RefreshTokens.Single(t => t.RevokedAt != null);
        used.RevokedAt = DateTime.UtcNow.AddMinutes(-1);
        await Db.SaveChangesAsync();

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => auth.RefreshAsync(first.RefreshToken.Token));
        await Assert.ThrowsAsync<AuthenticationFailedException>(() => auth.RefreshAsync(second.RefreshToken.Token));
    }

    [Fact]
    public async Task Logout_MakesRefreshTokenInvalid()
    {
        var login = await LogInWithCodeAsync();
        var auth = Get<ILoginService>();

        await auth.LogoutAsync(login.RefreshToken.Token);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => auth.RefreshAsync(login.RefreshToken.Token));
    }

    private async Task<AuthResult> LogInWithCodeAsync()
    {
        await CreateUserAsync("test1@test.dk", "Test1");
        var auth = Get<ILoginService>();
        var login = await auth.LoginAsync(new LoginRequest { Email = "test1@test.dk", Password = Password });

        return await auth.VerifyTwoFactorAsync(new VerifyTwoFactorRequest
        {
            TwoFactorToken = login.TwoFactorToken,
            Code = Codes.LastCode!,
        });
    }
}
