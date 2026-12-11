using LevelUp.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace LevelUp.Api.Services;

public interface ITaskDeletionService
{
    /// <summary>
    /// Sletter opgaverne i en transaktion. Point-historikken bevares, og påmindelserne slettes.
    /// Kalderen skal have tjekket at opgaverne tilhører brugeren.
    /// </summary>
    Task DeleteAsync(IReadOnlyCollection<int> taskIds);
}

/// <summary>
/// Sletning af opgaver. Bruges af både TaskService (slet opgave/serie) og
/// ChallengeService (opgiv udfordring), så reglerne for oprydning kun står et sted.
/// </summary>
public class TaskDeletionService(AppDbContext db) : ITaskDeletionService
{
    public async Task DeleteAsync(IReadOnlyCollection<int> taskIds)
    {
        if (taskIds.Count == 0)
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Point-historikken bevares, men mister referencen til opgaven
        await db.PointTransactions
            .Where(t => t.TaskId != null && taskIds.Contains(t.TaskId.Value))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.TaskId, (int?)null));

        // Påmindelser for en slettet opgave giver ikke mening
        await db.Reminders
            .Where(r => r.TaskId != null && taskIds.Contains(r.TaskId.Value))
            .ExecuteDeleteAsync();

        await db.Tasks
            .Where(t => taskIds.Contains(t.Id))
            .ExecuteDeleteAsync();

        await transaction.CommitAsync();
    }
}
