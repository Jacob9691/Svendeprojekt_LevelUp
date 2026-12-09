using LevelUp.Api.Common;
using LevelUp.Api.Dtos;
using LevelUp.Api.Services;

namespace LevelUp.Tests;

public class DashboardTests : TestBase
{
    [Fact]
    public async Task CompletingTask_GivesXpAndPoints()
    {
        await LogInAsync("test1@test.dk", "Test1");
        var tasks = Get<ITaskService>();
        var task = await tasks.CreateTaskAsync(new CreateTaskRequest { Title = "Løb en tur", ScheduledStart = DateTime.Today.AddHours(9) });

        var result = await tasks.CompleteTaskAsync(task.Id);

        Assert.Equal(Rewards.TaskXp, result.TotalXp);
        Assert.Equal(Rewards.TaskPoints, result.CoinBalance);
        Assert.Contains(result.UnlockedAchievements, a => a.Name == "Første skridt");
    }

    [Fact]
    public async Task Task_CannotBeCompletedTwice()
    {
        await LogInAsync("test1@test.dk", "Test1");
        var tasks = Get<ITaskService>();
        var task = await tasks.CreateTaskAsync(new CreateTaskRequest { Title = "Løb en tur", ScheduledStart = DateTime.Today.AddHours(9) });
        await tasks.CompleteTaskAsync(task.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => tasks.CompleteTaskAsync(task.Id));
    }
}
