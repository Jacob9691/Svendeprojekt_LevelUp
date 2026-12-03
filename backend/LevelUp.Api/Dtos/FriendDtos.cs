using System.ComponentModel.DataAnnotations;
using LevelUp.Api.Models;

namespace LevelUp.Api.Dtos;

/// <summary>En ven. UserId bruges til at hente vennens ugeplan.</summary>
public record FriendDto(int UserId, string DisplayName, string Email, int Level, DateTime FriendsSince);

/// <summary>En venneanmodning – enten modtaget (Incoming) eller sendt (Outgoing).</summary>
public record FriendRequestDto(int Id, int UserId, string DisplayName, string Email, DateTime CreatedAt);

public record FriendsOverviewDto(
    List<FriendDto> Friends,
    List<FriendRequestDto> Incoming,
    List<FriendRequestDto> Outgoing);

public class SendFriendRequest
{
    [Display(Name = "E-mail")]
    [Required(ErrorMessage = ValidationMessages.Required)]
    [EmailAddress(ErrorMessage = ValidationMessages.Email)]
    [MaxLength(255, ErrorMessage = ValidationMessages.MaxLength)]
    public string Email { get; init; } = string.Empty;
}

/// <summary>
/// En opgave i en vens ugeplan. Beskrivelsen er udeladt – venner ser kun titel, tidspunkt og om den er gjort.
/// </summary>
public record FriendTaskDto(
    int Id,
    int UserId,
    string Title,
    DateTime ScheduledStart,
    DateTime? ScheduledEnd,
    TaskItemStatus Status);
