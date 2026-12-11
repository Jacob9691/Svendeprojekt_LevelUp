using LevelUp.Api.Data;
using LevelUp.Api.Dtos;
using LevelUp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LevelUp.Api.Services;

/// <summary>
/// Adskilt fra IChallengeService, som controlleren bruger: TaskService har kun brug
/// for at tælle en udfordring op og skal ikke kende til at starte eller opgive dem.
/// </summary>
public interface IChallengeProgressService
{
    /// <summary>
    /// Kaldes når en opgave er gennemført. Tæller udfordringen op, hvis opgaven hører til en,
    /// og giver bonus, når den er færdig. Gemmer ikke - kalderen kalder SaveChanges.
    /// </summary>
    Task<ChallengeProgressDto?> RegisterCompletionAsync(TaskItem task, AppUser user);
}

public class ChallengeProgressService(AppDbContext db, IRewardService rewardService) : IChallengeProgressService
{
    public async Task<ChallengeProgressDto?> RegisterCompletionAsync(TaskItem task, AppUser user)
    {
        if (task.SeriesId is null)
        {
            return null;
        }

        var userChallenge = await db.UserChallenges
            .Include(uc => uc.Challenge)
            .SingleOrDefaultAsync(uc => uc.UserId == user.Id
                                        && uc.SeriesId == task.SeriesId
                                        && uc.CompletedAt == null);

        if (userChallenge is null)
        {
            return null;
        }

        var challenge = userChallenge.Challenge!;
        userChallenge.Progress++;

        var completed = userChallenge.Progress >= challenge.RequiredCount;

        if (completed)
        {
            userChallenge.CompletedAt = DateTime.UtcNow;
            rewardService.GrantChallengeReward(user, challenge);
        }

        return new ChallengeProgressDto(
            challenge.Id,
            challenge.Name,
            userChallenge.Progress,
            challenge.RequiredCount,
            completed,
            challenge.RewardXp,
            challenge.RewardCoins);
    }
}
