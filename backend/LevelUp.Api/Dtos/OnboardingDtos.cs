using System.ComponentModel.DataAnnotations;

namespace LevelUp.Api.Dtos;

/// <summary>
/// Det brugeren har valgt i onboarding: hvornår de har tid, hvilke opgaver de vil have i ugeplanen,
/// og hvordan de vil mindes om dem. Opgaverne lægges i kalenderen for de næste <see cref="Weeks"/> uger.
/// </summary>
public class OnboardingRequest : IValidatableObject
{
    [Display(Name = "Opgaverne")]
    [MaxLength(20, ErrorMessage = "Vælg højst {1} opgaver.")]
    public List<OnboardingTaskRequest> Tasks { get; init; } = [];

    /// <summary>Hvornår brugeren har tid. Gemmes i weekly_availability.</summary>
    [Display(Name = "Tidsrummene")]
    [MaxLength(50, ErrorMessage = "Vælg højst {1} tidsrum.")]
    public List<AvailabilityRequest> Availability { get; init; } = [];

    [Display(Name = "Antal uger")]
    [Range(1, 8, ErrorMessage = ValidationMessages.Range)]
    public int Weeks { get; init; } = 4;

    public bool EmailReminders { get; init; } = true;
    public bool SmsReminders { get; init; }

    [Display(Name = "Tidspunktet for påmindelser")]
    [Range(5, 1440, ErrorMessage = ValidationMessages.Range)]
    public int ReminderMinutesBefore { get; init; } = 30;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Listernes elementer valideres ikke automatisk, så det gøres her
        for (var i = 0; i < Tasks.Count; i++)
        {
            var task = Tasks[i];
            var field = $"{nameof(Tasks)}[{i}]";

            if (string.IsNullOrWhiteSpace(task.Title))
            {
                yield return new ValidationResult("Giv opgaven en titel.", [$"{field}.{nameof(task.Title)}"]);
            }
            else if (task.Title.Trim().Length > 150)
            {
                yield return new ValidationResult("Titlen må højst være 150 tegn.", [$"{field}.{nameof(task.Title)}"]);
            }

            if (task.Days.Count == 0)
            {
                var message = string.IsNullOrWhiteSpace(task.Title)
                    ? "Vælg mindst én dag."
                    : $"Vælg mindst én dag til \"{task.Title.Trim()}\".";
                yield return new ValidationResult(message, [$"{field}.{nameof(task.Days)}"]);
            }

            if (task.DurationMinutes is < 5 or > 480)
            {
                yield return new ValidationResult("Varigheden skal være mellem 5 minutter og 8 timer.",
                    [$"{field}.{nameof(task.DurationMinutes)}"]);
            }
        }

        for (var i = 0; i < Availability.Count; i++)
        {
            if (Availability[i].EndTime <= Availability[i].StartTime)
            {
                yield return new ValidationResult("Et tidsrum skal slutte efter det starter.", [$"{nameof(Availability)}[{i}]"]);
            }
        }
    }
}

/// <summary>En opgave der gentages på de valgte ugedage, f.eks. "Træning" mandag, onsdag og fredag kl. 17.</summary>
public class OnboardingTaskRequest
{
    public string Title { get; init; } = string.Empty;
    public List<DayOfWeek> Days { get; init; } = [];
    public TimeOnly StartTime { get; init; }
    public int DurationMinutes { get; init; } = 30;
}

public class AvailabilityRequest
{
    public DayOfWeek Day { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
}

/// <summary>Hvor mange opgaver der blev lagt i kalenderen, og hvornår den første er.</summary>
public record OnboardingResponse(int TasksCreated, DateTime? FirstTaskStart);
