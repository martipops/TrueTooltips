using System;
using System.Linq;
using Terraria;
using Terraria.ID;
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
            return TooltipLineCompat.ChooseAmmo(Player, item);

        if (item.tileWand > 0)
            return Array.Find(Player.inventory, i => i.type == item.tileWand && i.stack > 0);

        return null;
    }

    public static long PriceOfStack(Item item)
    {
        if (item.GetStoreValue() <= 0)
            return 0;

        Player.GetItemExpectedPrice(item, out long sellPrice, out long buyPrice);
        if (item.buy)
            return item.stack * buyPrice;

        const int sellDivisor = 5;
        long value = item.isAShopItem || item.buyOnce ? buyPrice : sellPrice;
        if (value <= 0)
            return 0;

        long sellPerItem = Math.Max(1, value / sellDivisor);
        long total = sellPerItem * item.stack;

        // Recently purchased items sell back for the full price.
        int sellback = Main.shopSellbackHelper.GetAmount(item);
        if (sellback > 0)
            total += (buyPrice - sellPerItem) * Math.Min(sellback, item.stack);

        return total;
    }

    public readonly record struct Shot(int Damage, float Knockback, float Velocity);

    public static Shot? PreviewShot(Item weapon, Item ammo)
    {
        if (weapon.useAmmo <= 0 || ammo == null)
            return null;

        if (!Player.PickAmmo(weapon, out _, out float speed, out int damage, out float knockback,
                out int ammoType, dontConsume: true) || ammoType != ammo.type)
            return null;

        // PickAmmo's public overload applies player knockback before ammo. Firing applies it after.
        if (weapon.ModItem == null && ammo.ModItem == null)
        {
            const float quiverBonus = 1.1f;
            bool quiver = Player.magicQuiver && (weapon.useAmmo == AmmoID.Arrow || weapon.useAmmo == AmmoID.Stake);
            float weaponKnockback = weapon.knockBack * (quiver ? quiverBonus : 1);
            knockback = Player.GetWeaponKnockback(weapon, weaponKnockback + ammo.knockBack);
        }

        return new Shot(damage, knockback, speed);
    }

    private const int TicksPerSecond = 60;

    public static double FlightSeconds(int wingSlot) =>
        Math.Round((double)ArmorIDs.Wing.Sets.Stats[wingSlot].FlyTime / TicksPerSecond, 2);

    public static double MiningRate(Item item)
    {
        float multiplier = item.channel ? 1f : Player.pickSpeed;
        int ticks = CombinedHooks.TotalUseTime(item.useTime * multiplier, Player, item);
        // Held tools reset their countdown on the tick after zero.
        return Rate(item.channel ? ticks + 1 : ticks);
    }

    public static string AttackRate(Item item)
    {
        // These held projectiles time their own volleys independently of item speed.
        const int initialInterval = 24, laserInterval = 6, phantasmInterval = 18;
        if (item.type == ItemID.LaserMachinegun)
            return $"{Rate(initialInterval)}-{Rate(laserInterval)}";
        if (item.type == ItemID.Phantasm)
            return $"{Rate(initialInterval)}-{Rate(phantasmInterval)}";

        if (item.channel || ItemID.Sets.Yoyo[item.type] || ItemID.Sets.gunProj[item.type] ||
            item.useTime <= 0 || item.useAnimation <= 0)
            return null;

        int animation = CombinedHooks.TotalAnimationTime(item.useAnimation, Player, item);
        int delay = (int)(item.reuseDelay / CombinedHooks.TotalUseSpeedMultiplier(Player, item));
        int shots = 1;
        if (item.shoot > 0 && !item.shootsEveryUse && item.useAnimation > item.useTime)
        {
            int interval = CombinedHooks.TotalUseTime(item.useTime, Player, item);
            shots = 1 + (animation - 1) / interval;
            if (item.useLimitPerAnimation is int limit)
                shots = Math.Min(shots, limit);
        }

        return Rate(animation + delay, shots).ToString();
    }

    private static double Rate(int ticks, int uses = 1) =>
        Math.Round((double)TicksPerSecond * uses / ticks, 2);
}
