namespace LevelUp.Api.Models;

/// <summary>
/// Et refresh token, som giver et nyt access token, når det gamle udløber. Selve tokenet ligger kun i en
/// HttpOnly-cookie hos brugeren. Databasen gemmer kun en SHA-256-hash af det, så et læk af databasen
/// ikke kan bruges til at logge ind.
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    /// <summary>Sat når tokenet er brugt (og erstattet af et nyt) eller brugeren er logget ud.</summary>
    public DateTime? RevokedAt { get; set; }

    public AppUser? User { get; set; }
}
