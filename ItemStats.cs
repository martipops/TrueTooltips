using System;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace TrueTooltips;

internal static class ItemStats
{
    private static Player Player => Main.LocalPlayer;

    /// <summary>What the item would consume right now, in the same order the game picks it. Null if it has none.</summary>
    public static Item FindAmmo(Item item)
    {
        if (item.fishingPole > 0)
        {
            // Player.Fishing_GetBait is private: ammo slots first, then the main inventory.
            Item[] inventory = Player.inventory;
            return inventory[54..58].Concat(inventory[..50]).FirstOrDefault(i => i.stack > 0 && i.bait > 0);
        }

        if (item.useAmmo > 0)
            return Player.ChooseAmmo(item);

        if (item.tileWand > 0)
            return Array.Find(Player.inventory, i => i.type == item.tileWand && i.stack > 0);

        return null;
    }

    public static long PriceOfStack(Item item)
    {
        if (item.value == 0 && !item.shopCustomPrice.HasValue)
            return 0;

        Player.GetItemExpectedPrice(item, out long sellPrice, out long buyPrice);
        if (item.buy)
            return item.stack * buyPrice;

        long sellPerItem = (item.isAShopItem || item.buyOnce ? buyPrice : sellPrice) / 5;
        long total = sellPerItem * item.stack;

        // Items just sold to a shop can be bought back at full price.
        int sellback = Main.shopSellbackHelper.GetAmount(item);
        if (sellback > 0)
            total += (buyPrice - sellPerItem) * Math.Min(sellback, item.stack);

        return total;
    }

    public static int Damage(Item item, Item ammo) =>
        Player.GetWeaponDamage(item) + Player.GetWeaponDamage(ammo);

    public static float Knockback(Item item, Item ammo)
    {
        float baseKnockback = item.knockBack + (ammo?.knockBack ?? 0);
        return Player.GetWeaponKnockback(item, baseKnockback);
    }

    public static double AttacksPerSecond(Item item)
    {
        // The reuse delay starts once the use animation ends, so one attack takes both.
        int animationTicks = CombinedHooks.TotalAnimationTime(item.useAnimation, Player, item);
        float delayTicks = item.reuseDelay / CombinedHooks.TotalUseSpeedMultiplier(Player, item);
        return Math.Round(60f / (animationTicks + delayTicks), 2);
    }
}
