using LevelUp.Api.Common;
using LevelUp.Api.Services;

namespace LevelUp.Tests;

public class ShopTests : TestBase
{
    [Fact]
    public async Task PurchaseWithEnoughPoints_DeductsPrice()
    {
        await LogInAsync("test1@test.dk", "Test1", coins: 100);

        // Vare 1: Ridderhjelm til 50 points
        var result = await Get<IShopService>().PurchaseAsync(1);

        Assert.Equal(50, result.CoinBalance);
        Assert.Equal("Ridderhjelm", result.Item.Name);
    }

    [Fact]
    public async Task PurchaseWithTooFewPoints_IsRejected()
    {
        await LogInAsync("test1@test.dk", "Test1", coins: 10);

        await Assert.ThrowsAsync<BusinessRuleException>(() => Get<IShopService>().PurchaseAsync(1));
    }
}
