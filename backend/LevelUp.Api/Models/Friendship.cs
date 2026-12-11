namespace LevelUp.Api.Models;

/// <summary>
/// Et venskab mellem to brugere. Oprettes som en anmodning (Pending) fra Requester til Addressee og
/// bliver Accepted, når modtageren siger ja. Der findes højst en række pr. par, uanset retning.
/// </summary>
public class Friendship
{
    public int Id { get; set; }
    public int RequesterId { get; set; }
    public int AddresseeId { get; set; }
    public FriendshipStatus Status { get; set; } = FriendshipStatus.Pending;
    public DateTime CreatedAt { get; set; }
    public DateTime? AcceptedAt { get; set; }

    public AppUser? Requester { get; set; }
    public AppUser? Addressee { get; set; }
}

public enum FriendshipStatus
{
    Pending,
    Accepted,
}
