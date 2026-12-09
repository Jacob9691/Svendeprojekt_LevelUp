using LevelUp.Api.Dtos;
using LevelUp.Api.Services;

namespace LevelUp.Tests;

public class GoalsTests : TestBase
{
    [Fact]
    public async Task StartingChallenge_AddsTasksToWeekPlan()
    {
        await LogInAsync("test1@test.dk", "Test1");
        var start = new DateTime(2026, 12, 7, 8, 0, 0);

        // Udfordring 1: "7 dages gåtur"
        var challenge = await Get<IChallengeService>().StartAsync(1, new StartChallengeRequest { ScheduledStart = start });

        Assert.Equal(ChallengeStatus.Active, challenge.Status);
        Assert.Equal(7, (await Get<ITaskService>().GetTasksAsync(start, start.AddDays(7))).Count);
    }

    [Fact]
    public async Task Achievements_StartLocked()
    {
        await LogInAsync("test1@test.dk", "Test1");

        var achievements = await Get<IAchievementService>().GetAchievementsAsync();

        Assert.NotEmpty(achievements);
        Assert.All(achievements, a => Assert.Null(a.UnlockedAt));
    }
}
