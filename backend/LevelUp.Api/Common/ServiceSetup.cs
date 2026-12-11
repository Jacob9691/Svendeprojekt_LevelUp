using LevelUp.Api.Services;

namespace LevelUp.Api.Common;

public static class ServiceSetup
{
    /// <summary>
    /// Registrerer app'ens services. Bruges af både Program.cs og testene, så de altid får de samme
    /// implementeringer. Alle afhænger af interfaces, så en implementering kan skiftes her uden at
    /// røre de klasser, der bruger den.
    /// </summary>
    public static IServiceCollection AddLevelUpServices(this IServiceCollection services)
    {
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<ITaskDeletionService, TaskDeletionService>();
        services.AddScoped<IRewardService, RewardService>();
        services.AddScoped<IShopService, ShopService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IAchievementService, AchievementService>();
        services.AddScoped<IChallengeService, ChallengeService>();
        services.AddScoped<IChallengeProgressService, ChallengeProgressService>();
        services.AddScoped<IOnboardingService, OnboardingService>();
        services.AddScoped<IFriendService, FriendService>();

        return services;
    }
}
