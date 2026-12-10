using System.Security.Cryptography;
using System.Text;
using LevelUp.Api.Common;
using LevelUp.Api.Data;
using LevelUp.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LevelUp.Api.Services;

public record IssuedRefreshToken(string Token, DateTime ExpiresAt);

public interface IRefreshTokenService
{
    /// <summary>Opretter et nyt refresh token til brugeren efter login.</summary>
    Task<IssuedRefreshToken> CreateAsync(int userId);

    /// <summary>
    /// Bruger tokenet og erstatter det med et nyt (rotation). Hvert token kan kun bruges én gang.
    /// Kaster <see cref="AuthenticationFailedException"/>, hvis tokenet ikke er gyldigt.
    /// </summary>
    Task<(AppUser User, IssuedRefreshToken Token)> RotateAsync(string? token);

    /// <summary>Gør tokenet ugyldigt ved log ud. Gør ingenting, hvis det ikke findes.</summary>
    Task RevokeAsync(string? token);
}

public class RefreshTokenService(
    AppDbContext db,
    IOptions<JwtOptions> options,
    ILogger<RefreshTokenService> logger) : IRefreshTokenService
{
    private const string SessionExpiredMessage = "Din session er udløbet. Log ind igen.";

    /// <summary>
    /// Bliver et brugt token sendt igen efter dette tidsrum, er det sandsynligvis stjålet. Inden for tidsrummet
    /// er det oftest bare to faner eller kald, der fornyer samtidig.
    /// </summary>
    private static readonly TimeSpan ReuseGracePeriod = TimeSpan.FromSeconds(30);

    private readonly JwtOptions _options = options.Value;

    public async Task<IssuedRefreshToken> CreateAsync(int userId)
    {
        var now = DateTime.UtcNow;

        // Rydder op i brugerens gamle tokens, så tabellen ikke vokser
        var old = await db.RefreshTokens
            .Where(t => t.UserId == userId && (t.ExpiresAt <= now || t.RevokedAt != null && t.RevokedAt < now.AddDays(-1)))
            .ToListAsync();
        db.RefreshTokens.RemoveRange(old);

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var expiresAt = now.AddDays(_options.RefreshTokenDays);

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(token),
            CreatedAt = now,
            ExpiresAt = expiresAt,
        });
        await db.SaveChangesAsync();

        return new IssuedRefreshToken(token, expiresAt);
    }

    public async Task<(AppUser User, IssuedRefreshToken Token)> RotateAsync(string? token)
    {
        if (string.IsNullOrEmpty(token))
        {
            throw SessionExpired();
        }

        var hash = Hash(token);
        var stored = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);

        var now = DateTime.UtcNow;

        if (stored?.User is null || stored.ExpiresAt <= now)
        {
            throw SessionExpired();
        }

        if (stored.RevokedAt is { } revokedAt)
        {
            if (now - revokedAt > ReuseGracePeriod)
            {
                // Et brugt token er sendt igen: log brugeren ud overalt, så en tyv ikke kan fortsætte
                await RevokeAllAsync(stored.UserId, now);
                logger.LogWarning("Brugt refresh token genbrugt for bruger {UserId}. Alle sessioner er logget ud", stored.UserId);
            }

            throw SessionExpired();
        }

        stored.RevokedAt = now;
        var next = await CreateAsync(stored.UserId);

        return (stored.User, next);
    }

    public async Task RevokeAsync(string? token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return;
        }

        var hash = Hash(token);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAt == null);

        if (stored is not null)
        {
            stored.RevokedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }
    }

    private async Task RevokeAllAsync(int userId, DateTime now)
    {
        var active = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync();

        foreach (var token in active)
        {
            token.RevokedAt = now;
        }

        await db.SaveChangesAsync();
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static AuthenticationFailedException SessionExpired() => new(SessionExpiredMessage, "sessionExpired");
}
