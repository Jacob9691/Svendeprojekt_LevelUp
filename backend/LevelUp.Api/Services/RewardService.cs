using LevelUp.Api.Data;
using LevelUp.Api.Models;

namespace LevelUp.Api.Services;

/// <summary>Belønning for at gennemføre en opgave.</summary>
public static class Rewards
{
    public const int TaskXp = 20;
    public const int TaskPoints = 10;
}

/// <summary>Den XP og de points, brugeren lige har fået.</summary>
public record GrantedReward(int Xp, int Coins);

public interface IRewardService
{
    /// <summary>Giver XP og points for en gennemført opgave. Gemmer ikke - kalderen kalder SaveChanges.</summary>
    GrantedReward GrantTaskReward(AppUser user, TaskItem task);

    /// <summary>Giver bonus for en gennemført udfordring. Gemmer ikke - kalderen kalder SaveChanges.</summary>
    GrantedReward GrantChallengeReward(AppUser user, Challenge challenge);
}

/// <summary>
/// Det eneste sted, der giver brugeren XP og points. Hver belønning skrives også i point-historikken,
/// så saldoen og historikken altid passer sammen.
/// </summary>
public class RewardService(AppDbContext db) : IRewardService
{
    public GrantedReward GrantTaskReward(AppUser user, TaskItem task) =>
        Grant(user, Rewards.TaskXp, Rewards.TaskPoints, PointTransactionType.TaskReward, task.Id);

    public GrantedReward GrantChallengeReward(AppUser user, Challenge challenge) =>
        Grant(user, challenge.RewardXp, challenge.RewardCoins, PointTransactionType.ChallengeReward, taskId: null);

    private GrantedReward Grant(AppUser user, int xp, int coins, PointTransactionType type, int? taskId)
    {
        user.TotalXp += xp;
        user.CoinBalance += coins;

        db.PointTransactions.Add(new PointTransaction
        {
            UserId = user.Id,
            TaskId = taskId,
            Amount = coins,
            Type = type,
        });

        return new GrantedReward(xp, coins);
    }
}
