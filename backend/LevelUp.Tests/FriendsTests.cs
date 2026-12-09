using LevelUp.Api.Dtos;
using LevelUp.Api.Services;

namespace LevelUp.Tests;

public class FriendsTests : TestBase
{
    [Fact]
    public async Task AcceptedRequest_MakesThemFriends()
    {
        var test1 = await CreateUserAsync("test1@test.dk", "Test1");
        var test2 = await CreateUserAsync("test2@test.dk", "Test2");
        var friends = Get<IFriendService>();

        CurrentUser.UserId = test1.Id;
        var sent = await friends.SendRequestAsync(new SendFriendRequest { Email = "test2@test.dk" });
        CurrentUser.UserId = test2.Id;
        var overview = await friends.AcceptRequestAsync(sent.Outgoing[0].Id);

        Assert.Equal("Test1", Assert.Single(overview.Friends).DisplayName);
    }

    [Fact]
    public async Task RemovedFriend_CanBeAddedAgain()
    {
        var test1 = await CreateUserAsync("test1@test.dk", "Test1");
        // Test2 har kun bekræftet sin konto via SMS
        var test2 = await CreateUserAsync("test2@test.dk", "Test2", emailConfirmed: false);
        var friends = Get<IFriendService>();

        CurrentUser.UserId = test1.Id;
        var sent = await friends.SendRequestAsync(new SendFriendRequest { Email = "test2@test.dk" });
        CurrentUser.UserId = test2.Id;
        await friends.AcceptRequestAsync(sent.Outgoing[0].Id);
        await friends.RemoveFriendAsync(test1.Id);

        CurrentUser.UserId = test1.Id;
        var overview = await friends.SendRequestAsync(new SendFriendRequest { Email = "test2@test.dk" });

        Assert.Single(overview.Outgoing);
    }
}
