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
        var auth = Get<IAuthService>();

        var login = await auth.LoginAsync(new LoginRequest { Email = "test1@test.dk", Password = Password });
        var result = await auth.VerifyTwoFactorAsync(new VerifyTwoFactorRequest
        {
            TwoFactorToken = login.TwoFactorToken,
            Code = Codes.LastCode!,
        });

        Assert.False(string.IsNullOrEmpty(result.AccessToken));
        Assert.Equal("Test1", result.User.DisplayName);
    }

    [Fact]
    public async Task WrongPassword_IsRejected()
    {
        await CreateUserAsync("test1@test.dk", "Test1");

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            Get<IAuthService>().LoginAsync(new LoginRequest { Email = "test1@test.dk", Password = "Forkert123" }));
    }
}
