using LevelUp.Api.Dtos;
using LevelUp.Api.Services.Reminders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LevelUp.Api.Controllers;

/// <summary>
/// Påmindelser sendes automatisk af en baggrundstjeneste. Indstillingerne (til/fra og hvor længe før)
/// ligger under api/profile/settings.
/// </summary>
[ApiController]
[Route("api/reminders")]
public class RemindersController(IReminderService reminderService) : ControllerBase
{
    /// <summary>De seneste påmindelser, der er sendt til brugeren.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ReminderDto>>> GetRecent() =>
        await reminderService.GetRecentAsync();

    /// <summary>Sender en testpåmindelse med det samme på de kanaler, brugeren har slået til.</summary>
    [HttpPost("test")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<ActionResult<MessageResponse>> SendTest() =>
        await reminderService.SendTestAsync();
}
