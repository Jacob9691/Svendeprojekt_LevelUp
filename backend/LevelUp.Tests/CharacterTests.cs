using LevelUp.Api.Services;

namespace LevelUp.Tests;

public class CharacterTests : TestBase
{
    [Fact]
    public async Task EquippingNewHat_UnequipsOldHat()
    {
        await LogInAsync("test1@test.dk", "Test1", coins: 500);
        var shop = Get<IShopService>();
        var inventory = Get<IInventoryService>();
        var helmet = (await shop.PurchaseAsync(1)).Item;
        var wizardHat = (await shop.PurchaseAsync(2)).Item;

        await inventory.EquipAsync(helmet.Id);
        await inventory.EquipAsync(wizardHat.Id);

        var equipped = (await inventory.GetInventoryAsync()).Where(i => i.IsEquipped);
        Assert.Equal("Troldmandshat", Assert.Single(equipped).Name);
    }

    [Fact]
    public async Task Unequip_RemovesItemFromCharacter()
    {
        await LogInAsync("test1@test.dk", "Test1", coins: 100);
        var inventory = Get<IInventoryService>();
        var helmet = (await Get<IShopService>().PurchaseAsync(1)).Item;
        await inventory.EquipAsync(helmet.Id);

        var result = await inventory.UnequipAsync(helmet.Id);

        Assert.False(result.IsEquipped);
    }
}
