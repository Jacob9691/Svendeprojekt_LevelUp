using LevelUp.Api.Dtos;
using LevelUp.Api.Services;

namespace LevelUp.Tests;

public class ProfileTests : TestBase
{
    [Fact]
    public async Task ChangeName_UpdatesDisplayName()
    {
        await LogInAsync("test1@test.dk", "Test1");

        var profile = await Get<IProfileService>().UpdateProfileAsync(new UpdateProfileRequest { DisplayName = "Nyt navn" });

        Assert.Equal("Nyt navn", profile.DisplayName);
    }

    [Fact]
    public async Task ShowsLevelBasedOnXp()
    {
        var test1 = await LogInAsync("test1@test.dk", "Test1");
        test1.TotalXp = 250; // 100 til level 2, så 150 af de 200 til level 3
        await Db.SaveChangesAsync();

        var profile = await Get<IProfileService>().GetProfileAsync();

        Assert.Equal(2, profile.Level);
        Assert.Equal(150, profile.XpIntoLevel);
    }
}
