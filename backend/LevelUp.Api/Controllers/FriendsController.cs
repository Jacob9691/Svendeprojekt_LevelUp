using LevelUp.Api.Dtos;
using LevelUp.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LevelUp.Api.Controllers;

/// <summary>
/// Venner og venneanmodninger. Venner kan se hinandens ugeplaner (titel og tidspunkt, ikke beskrivelse).
/// Alle ændringer returnerer den opdaterede oversigt, så frontenden ikke skal hente den igen.
/// </summary>
[ApiController]
[Route("api/friends")]
public class FriendsController(IFriendService friendService) : ControllerBase
{
    /// <summary>Venner, modtagne og sendte anmodninger.</summary>
    [HttpGet]
    public async Task<ActionResult<FriendsOverviewDto>> GetOverview() =>
        await friendService.GetOverviewAsync();

    /// <summary>
    /// Sender en venneanmodning til brugeren med e-mailen. Har vedkommende allerede spurgt dig, bliver I venner med det samme.
    /// Begrænset som auth-endpoints, så man ikke kan gætte e-mails.
    /// </summary>
    [HttpPost("requests")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<ActionResult<FriendsOverviewDto>> SendRequest(SendFriendRequest request) =>
        await friendService.SendRequestAsync(request);

    [HttpPost("requests/{id:int}/accept")]
    public async Task<ActionResult<FriendsOverviewDto>> AcceptRequest(int id) =>
        await friendService.AcceptRequestAsync(id);

    /// <summary>Afviser en modtaget anmodning eller trækker en sendt tilbage.</summary>
    [HttpDelete("requests/{id:int}")]
    public async Task<ActionResult<FriendsOverviewDto>> DeleteRequest(int id) =>
        await friendService.DeleteRequestAsync(id);

    /// <summary>Fjerner en ven. Begge mister adgangen til hinandens ugeplan.</summary>
    [HttpDelete("{friendUserId:int}")]
    public async Task<ActionResult<FriendsOverviewDto>> RemoveFriend(int friendUserId) =>
        await friendService.RemoveFriendAsync(friendUserId);

    /// <summary>
    /// Opgaver i perioden for de valgte venner, f.eks. ?from=…&amp;to=…&amp;userIds=2&amp;userIds=5.
    /// Perioden kan højst være 42 dage.
    /// </summary>
    [HttpGet("tasks")]
    public async Task<ActionResult<List<FriendTaskDto>>> GetFriendTasks(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int[] userIds) =>
        await friendService.GetFriendTasksAsync(from, to, userIds.Distinct().ToList());
}
