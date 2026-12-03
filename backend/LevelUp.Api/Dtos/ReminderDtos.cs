using LevelUp.Api.Models;

namespace LevelUp.Api.Dtos;

/// <summary>
/// En sendt (eller fejlet) påmindelse. TaskTitle er "Testpåmindelse" for tests. ScheduledAt er hvornår
/// den skulle sendes, i lokal tid ligesom opgaverne. SentAt er hvornår den blev sendt, i UTC.
/// </summary>
public record ReminderDto(
    int Id,
    int? TaskId,
    string TaskTitle,
    DateTime ScheduledAt,
    ReminderChannel Channel,
    ReminderStatus Status,
    DateTime? SentAt);
