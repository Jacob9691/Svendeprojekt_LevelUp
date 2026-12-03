using LevelUp.Api.Dtos;
using LevelUp.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace LevelUp.Api.Controllers;

/// <summary>Opsætning af den første ugeplan for nye brugere.</summary>
[ApiController]
[Route("api/onboarding")]
public class OnboardingController(IOnboardingService onboardingService) : ControllerBase
{
    /// <summary>
    /// Gemmer hvornår brugeren har tid og deres påmindelser, og lægger de valgte opgaver i kalenderen
    /// som gentagende serier for de næste uger.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<OnboardingResponse>> Complete(OnboardingRequest request) =>
        await onboardingService.CompleteAsync(request);

    /// <summary>Springer onboarding over. Brugeren sendes ikke dertil igen.</summary>
    [HttpPost("skip")]
    public async Task<IActionResult> Skip()
    {
        await onboardingService.SkipAsync();
        return NoContent();
    }
}
