using LevelUp.Api.Common;
using Microsoft.Extensions.Options;

namespace LevelUp.Api.Services.Reminders;

/// <summary>
/// Kører i baggrunden, så længe API'et kører, og tjekker hvert minut (Reminders:IntervalSeconds)
/// om der er påmindelser, der skal sendes. Selve arbejdet ligger i <see cref="ReminderDispatcher"/>.
/// </summary>
public class ReminderBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<ReminderOptions> options,
    ILogger<ReminderBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("Automatiske påmindelser er slået fra (Reminders:Enabled)");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.IntervalSeconds));

        do
        {
            try
            {
                // DbContext er scoped, så der laves et nyt scope for hver runde
                await using var scope = scopeFactory.CreateAsyncScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<IReminderDispatcher>();

                var sent = await dispatcher.SendDueRemindersAsync(DateTime.UtcNow, stoppingToken);
                if (sent > 0)
                {
                    logger.LogInformation("Sendte {Count} påmindelse(r)", sent);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // En fejl (f.eks. databasen er nede) må ikke stoppe tjenesten - prøv igen næste runde
                logger.LogError(ex, "Fejl under afsendelse af påmindelser");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
