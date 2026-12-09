using LevelUp.Api.Dtos;
using LevelUp.Api.Models;
using LevelUp.Api.Services;

namespace LevelUp.Tests;

public class WeekPlanTests : TestBase
{
    private static readonly DateTime Monday = new(2026, 12, 7);

    [Fact]
    public async Task OnlyShowsTasksInTheWeek()
    {
        await LogInAsync("test1@test.dk", "Test1");
        var tasks = Get<ITaskService>();
        await tasks.CreateTaskAsync(new CreateTaskRequest { Title = "Denne uge", ScheduledStart = Monday.AddHours(10) });
        await tasks.CreateTaskAsync(new CreateTaskRequest { Title = "Næste uge", ScheduledStart = Monday.AddDays(7).AddHours(10) });

        var week = await tasks.GetTasksAsync(Monday, Monday.AddDays(7));

        Assert.Equal("Denne uge", Assert.Single(week).Title);
    }

    [Fact]
    public async Task RepeatingTask_CreatesOnePerWeekday()
    {
        await LogInAsync("test1@test.dk", "Test1");
        var tasks = Get<ITaskService>();

        await tasks.CreateTaskAsync(new CreateTaskRequest
        {
            Title = "Læs",
            ScheduledStart = Monday.AddHours(20),
            Repeat = RecurrenceFrequency.Weekdays,
            RepeatUntil = new DateOnly(2026, 12, 13),
        });

        Assert.Equal(5, (await tasks.GetTasksAsync(Monday, Monday.AddDays(7))).Count); // mandag-fredag
    }
}
