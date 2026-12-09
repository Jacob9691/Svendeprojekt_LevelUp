using LevelUp.Api.Common;
using LevelUp.Api.Data;
using LevelUp.Api.Models;
using LevelUp.Api.Services;
using LevelUp.Api.Services.Messaging;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LevelUp.Tests;

/// <summary>
/// Fælles opsætning for alle testklasser. Servicene sættes op som i Program.cs, men med en database
/// i hukommelsen (ny for hver test), og engangskoder gemmes i stedet for at blive sendt.
/// </summary>
public abstract class TestBase : IDisposable
{
    protected const string Password = "Hemmelig123";

    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    protected FakeCurrentUser CurrentUser { get; } = new();
    protected FakeCodeSender Codes { get; } = new();
    protected AppDbContext Db { get; }

    protected TestBase()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "LevelUp.Tests",
                ["Jwt:Audience"] = "LevelUp.Tests",
                ["Jwt:SigningKey"] = "en-test-noegle-der-er-mindst-32-tegn-lang",
                ["Smtp:Host"] = "localhost",
                ["Smtp:FromAddress"] = "test@levelup.local",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        var databaseName = Guid.NewGuid().ToString();
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(databaseName));
        services.AddLevelUpAuth(config);

        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<IShopService, ShopService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IAchievementService, AchievementService>();
        services.AddScoped<IChallengeService, ChallengeService>();
        services.AddScoped<IFriendService, FriendService>();

        // Erstatter den rigtige bruger fra JWT-tokenet og afsendelsen af e-mail/SMS
        services.AddSingleton<ICurrentUserService>(CurrentUser);
        services.AddSingleton<IVerificationCodeSender>(Codes);

        _provider = services.BuildServiceProvider();
        _scope = _provider.CreateScope();
        Db = Get<AppDbContext>();
        Db.Database.EnsureCreated(); // lægger shop-varer, achievements og udfordringer ind
    }

    protected T Get<T>() where T : notnull => _scope.ServiceProvider.GetRequiredService<T>();

    /// <summary>Opretter en bekræftet bruger med adgangskoden <see cref="Password"/>.</summary>
    protected async Task<AppUser> CreateUserAsync(string email, string name, bool emailConfirmed = true, int coins = 0)
    {
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            DisplayName = name,
            EmailConfirmed = emailConfirmed,
            PhoneNumber = "12345678",
            // Er e-mailen ikke bekræftet, er kontoen bekræftet via SMS
            PhoneNumberConfirmed = !emailConfirmed,
            CoinBalance = coins,
            Settings = new UserSettings(),
            Character = new UserCharacter(),
        };

        var result = await Get<UserManager<AppUser>>().CreateAsync(user, Password);
        Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(e => e.Description)));
        return user;
    }

    /// <summary>Opretter en bruger og gør den til den, der laver requests.</summary>
    protected async Task<AppUser> LogInAsync(string email, string name, int coins = 0)
    {
        var user = await CreateUserAsync(email, name, coins: coins);
        CurrentUser.UserId = user.Id;
        return user;
    }

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
        GC.SuppressFinalize(this);
    }

    protected sealed class FakeCurrentUser : ICurrentUserService
    {
        public int UserId { get; set; }
    }

    /// <summary>Gemmer den sidste engangskode, så testen kan bruge den.</summary>
    protected sealed class FakeCodeSender : IVerificationCodeSender
    {
        public string? LastCode { get; private set; }

        public Task SendAsync(AppUser user, TwoFactorMethod channel, CodePurpose purpose, string code, string? phoneNumber = null)
        {
            LastCode = code;
            return Task.CompletedTask;
        }
    }
}
