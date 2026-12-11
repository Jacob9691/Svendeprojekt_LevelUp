using LevelUp.Api.Common;
using LevelUp.Api.Data;
using LevelUp.Api.Dtos;
using LevelUp.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LevelUp.Api.Services;

public interface IFriendService
{
    Task<FriendsOverviewDto> GetOverviewAsync();

    /// <summary>
    /// Sender en venneanmodning til brugeren med e-mailen. Har den anden allerede sendt en anmodning
    /// til den nuværende bruger, accepteres den i stedet.
    /// </summary>
    Task<FriendsOverviewDto> SendRequestAsync(SendFriendRequest request);

    Task<FriendsOverviewDto> AcceptRequestAsync(int requestId);

    /// <summary>Afviser en modtaget anmodning eller trækker en sendt tilbage.</summary>
    Task<FriendsOverviewDto> DeleteRequestAsync(int requestId);

    Task<FriendsOverviewDto> RemoveFriendAsync(int friendUserId);

    /// <summary>
    /// Opgaver i perioden for de valgte venner. Id'er på brugere, der ikke er venner, ignoreres,
    /// så man aldrig kan se andres opgaver.
    /// </summary>
    Task<List<FriendTaskDto>> GetFriendTasksAsync(DateTime? from, DateTime? to, IReadOnlyCollection<int> userIds);
}

public class FriendService(AppDbContext db, ICurrentUserService currentUser) : IFriendService
{
    /// <summary>Hvor mange venners ugeplaner der kan hentes på en gang.</summary>
    public const int MaxFriendsPerRequest = 20;

    /// <summary>Længste periode der kan hentes - lidt over en måned, så både uge- og dagsvisning kan bruge det.</summary>
    public const int MaxDays = 42;

    public async Task<FriendsOverviewDto> GetOverviewAsync()
    {
        var userId = currentUser.UserId;

        var friendships = await db.Friendships
            .Where(f => f.RequesterId == userId || f.AddresseeId == userId)
            .Select(f => new FriendshipRow(
                f.Id,
                f.Status,
                f.CreatedAt,
                f.AcceptedAt,
                f.AddresseeId == userId,
                // Den anden bruger i venskabet
                f.RequesterId == userId ? f.AddresseeId : f.RequesterId,
                f.RequesterId == userId ? f.Addressee!.DisplayName : f.Requester!.DisplayName,
                f.RequesterId == userId ? f.Addressee!.Email : f.Requester!.Email,
                f.RequesterId == userId ? f.Addressee!.TotalXp : f.Requester!.TotalXp))
            .ToListAsync();

        var friends = friendships
            .Where(f => f.Status == FriendshipStatus.Accepted)
            .Select(f => new FriendDto(
                f.OtherId,
                f.OtherName,
                f.OtherEmail ?? string.Empty,
                LevelCalculator.FromTotalXp(f.OtherXp).Level,
                f.AcceptedAt ?? f.CreatedAt))
            .OrderBy(f => f.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var pending = friendships
            .Where(f => f.Status == FriendshipStatus.Pending)
            .OrderByDescending(f => f.CreatedAt)
            .ToList();

        return new FriendsOverviewDto(
            friends,
            pending.Where(f => f.Incoming).Select(ToRequestDto).ToList(),
            pending.Where(f => !f.Incoming).Select(ToRequestDto).ToList());

        static FriendRequestDto ToRequestDto(FriendshipRow f) =>
            new(f.Id, f.OtherId, f.OtherName, f.OtherEmail ?? string.Empty, f.CreatedAt);
    }

    public async Task<FriendsOverviewDto> SendRequestAsync(SendFriendRequest request)
    {
        var userId = currentUser.UserId;
        var email = request.Email.Trim();

        // Kontoen skal være bekræftet, men det kan være via e-mail eller SMS (samme regel som AccountConfirmation).
        // Kræves EmailConfirmed, kan en ven der kun har bekræftet sin telefon ikke findes igen, når man har fjernet dem.
        var other = await db.Users.FirstOrDefaultAsync(u =>
                u.Email == email && (u.EmailConfirmed || u.PhoneNumberConfirmed))
            ?? throw new BusinessRuleException("Der findes ingen bruger med den e-mail.", "userNotFound");

        if (other.Id == userId)
        {
            throw new BusinessRuleException("Du kan ikke tilføje dig selv som ven.", "cannotFriendSelf");
        }

        var existing = await db.Friendships.FirstOrDefaultAsync(f =>
            (f.RequesterId == userId && f.AddresseeId == other.Id) ||
            (f.RequesterId == other.Id && f.AddresseeId == userId));

        if (existing is null)
        {
            db.Friendships.Add(new Friendship { RequesterId = userId, AddresseeId = other.Id });
        }
        else if (existing.Status == FriendshipStatus.Accepted)
        {
            throw new BusinessRuleException($"Du er allerede ven med {other.DisplayName}.", "alreadyFriends");
        }
        else if (existing.RequesterId == userId)
        {
            throw new BusinessRuleException($"Du har allerede sendt en anmodning til {other.DisplayName}.", "requestAlreadySent");
        }
        else
        {
            // Den anden har allerede spurgt - så er I venner nu
            Accept(existing);
        }

        await db.SaveChangesAsync();
        return await GetOverviewAsync();
    }

    public async Task<FriendsOverviewDto> AcceptRequestAsync(int requestId)
    {
        var friendship = await db.Friendships.FirstOrDefaultAsync(f =>
                f.Id == requestId &&
                f.AddresseeId == currentUser.UserId &&
                f.Status == FriendshipStatus.Pending)
            ?? throw new NotFoundException("Venneanmodningen findes ikke.");

        Accept(friendship);
        await db.SaveChangesAsync();
        return await GetOverviewAsync();
    }

    public async Task<FriendsOverviewDto> DeleteRequestAsync(int requestId)
    {
        var userId = currentUser.UserId;
        var friendship = await db.Friendships.FirstOrDefaultAsync(f =>
                f.Id == requestId &&
                (f.RequesterId == userId || f.AddresseeId == userId) &&
                f.Status == FriendshipStatus.Pending)
            ?? throw new NotFoundException("Venneanmodningen findes ikke.");

        db.Friendships.Remove(friendship);
        await db.SaveChangesAsync();
        return await GetOverviewAsync();
    }

    public async Task<FriendsOverviewDto> RemoveFriendAsync(int friendUserId)
    {
        var userId = currentUser.UserId;
        var friendship = await db.Friendships.FirstOrDefaultAsync(f =>
                f.Status == FriendshipStatus.Accepted &&
                ((f.RequesterId == userId && f.AddresseeId == friendUserId) ||
                 (f.RequesterId == friendUserId && f.AddresseeId == userId)))
            ?? throw new NotFoundException("Vennen findes ikke.");

        db.Friendships.Remove(friendship);
        await db.SaveChangesAsync();
        return await GetOverviewAsync();
    }

    public async Task<List<FriendTaskDto>> GetFriendTasksAsync(
        DateTime? from, DateTime? to, IReadOnlyCollection<int> userIds)
    {
        ValidatePeriod(from, to, userIds);

        if (userIds.Count == 0)
        {
            return [];
        }

        var userId = currentUser.UserId;

        // Kun brugere der faktisk er venner med den nuværende bruger
        var friendIds = await db.Friendships
            .Where(f => f.Status == FriendshipStatus.Accepted && (f.RequesterId == userId || f.AddresseeId == userId))
            .Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId)
            .Where(id => userIds.Contains(id))
            .ToListAsync();

        return await db.Tasks
            .Where(t => friendIds.Contains(t.UserId) && t.ScheduledStart >= from && t.ScheduledStart < to)
            .OrderBy(t => t.ScheduledStart)
            .Select(t => new FriendTaskDto(t.Id, t.UserId, t.Title, t.ScheduledStart, t.ScheduledEnd, t.Status))
            .ToListAsync();
    }

    private static void ValidatePeriod(DateTime? from, DateTime? to, IReadOnlyCollection<int> userIds)
    {
        if (from is null || to is null)
        {
            throw new RequestValidationException("from", "Angiv både from og to.");
        }

        if (to <= from)
        {
            throw new RequestValidationException("to", "to skal være efter from.");
        }

        if ((to.Value - from.Value).TotalDays > MaxDays)
        {
            throw new RequestValidationException("to", $"Perioden kan højst være {MaxDays} dage.");
        }

        if (userIds.Count > MaxFriendsPerRequest)
        {
            throw new RequestValidationException("userIds", $"Du kan højst se {MaxFriendsPerRequest} venners ugeplaner på en gang.");
        }
    }

    private static void Accept(Friendship friendship)
    {
        friendship.Status = FriendshipStatus.Accepted;
        friendship.AcceptedAt = DateTime.UtcNow;
    }

    /// <summary>Et venskab set fra den nuværende brugers side.</summary>
    private sealed record FriendshipRow(
        int Id,
        FriendshipStatus Status,
        DateTime CreatedAt,
        DateTime? AcceptedAt,
        bool Incoming,
        int OtherId,
        string OtherName,
        string? OtherEmail,
        int OtherXp);
}
