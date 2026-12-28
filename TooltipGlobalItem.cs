using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.GameContent.UI;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace TrueTooltips;

internal partial class TooltipGlobalItem : GlobalItem
{
    private const string TextRoot = "Mods.TrueTooltips.Tooltips.";
    private const string LocalizationRoot = "Mods.TrueTooltips.Configs.Config.";

    // The ammo line goes right after the last of these, ahead of the item's description.
    private static readonly HashSet<string> LinesBeforeAmmo = new()
    {
        "Ammo", "AxePower", "BaitPower", "Consumable", "CritChance", "Damage", "Defense", "Equipable", "FishingPower",
        "HammerPower", "HealLife", "HealMana", "ItemName", "Knockback", "Material", "PickPower", "Placeable", "Speed",
        "TileBoost", "UseMana", "Velocity", "WingTime",
    };

    // Ammo types whose name isn't simply an item's name. The rest are named after the item with that ID.
    private static readonly Dictionary<int, string> AmmoTypeNames = new()
    {
        [AmmoID.Arrow] = "Arrow",
        [AmmoID.Coin] = "Coin",
        [AmmoID.Bullet] = "Bullet",
        [AmmoID.Sand] = "Sand",
        [AmmoID.Dart] = "Dart",
        [AmmoID.Rocket] = "Rocket",
        [AmmoID.Solution] = "Solution",
        [AmmoID.Flare] = "Flare",
    };

    private static Config Config => ModContent.GetInstance<Config>();

    private static Player Player => Main.LocalPlayer;

    private static bool CanEdit(TooltipLine line) =>
        line.Visible && line.Mod is "Terraria" or nameof(TrueTooltips);

    private static TooltipLine FindLine(List<TooltipLine> lines, string name)
    {
        foreach (var line in lines)
            if (line.Name == name && CanEdit(line))
                return line;

        return null;
    }

    public override void ModifyTooltips(Item item, List<TooltipLine> lines)
    {
        Config config = Config;
        bool combine = config.wpnPlusAmmoDmg || config.wpnPlusAmmoKb || config.wpnPlusAmmoVelocity;
        Item ammo = config.ammoLine || (combine && item.useAmmo > 0) ? ItemStats.FindAmmo(item) : null;
        var shot = combine ? ItemStats.PreviewShot(item, ammo) : null;

        if (item.type == ItemID.CoinGun)
            AddCoinGunLines(item, lines, config, shot);

        if (config.velocityLine.A > 0 && item.shootSpeed > 0)
            AddVelocityLine(config.wpnPlusAmmoVelocity ? shot?.Velocity ?? item.shootSpeed : item.shootSpeed, lines);

        if (item.IsACoin)
            AddCoinLines(item, lines);

        if (config.wingFlyTimeLine && item.wingSlot > 0 && item.wingSlot < ArmorIDs.Wing.Sets.Stats.Length)
            AddWingTimeLine(item, lines);

        TooltipLine ammoLine = config.ammoLine ? AddAmmoLine(item, ammo, lines) : null;

        if (config.priceLine)
            ReplacePriceLine(item, lines);

        AddModName(item, ammo, ammoLine, lines, config);
        if (item.type != ItemID.CoinGun && config.wpnPlusAmmoDmg && shot.HasValue)
            ImproveDamageLine(item, shot.Value.Damage, lines);

        if (config.knockbackLine)
            ImproveKnockbackLine(item, config.wpnPlusAmmoKb ? shot?.Knockback : null, lines);

        if (config.speedLine)
            ImproveSpeedLine(item, lines);

        if (item.ammo > 0 && !config.ammoCrit)
            FindLine(lines, "CritChance")?.Hide();

        ApplyLineColors(lines, config);
    }

    /// <summary>The Coin Gun has no damage of its own, so the game leaves out its stat lines.</summary>
    private void AddCoinGunLines(Item item, List<TooltipLine> lines, Config config, ItemStats.Shot? shot)
    {
        var stats = new List<TooltipLine>();
        if (config.wpnPlusAmmoDmg && shot.HasValue)
            stats.Add(new(Mod, "Damage", DamageText(item, shot.Value.Damage)));
        stats.Add(new(Mod, "CritChance", Language.GetTextValue(TextRoot + "Crit", Player.GetWeaponCrit(item))));

        // These start empty and get their text from ImproveSpeedLine and ImproveKnockbackLine.
        if (config.speedLine)
            stats.Add(new(Mod, "Speed", ""));
        if (config.knockbackLine)
            stats.Add(new(Mod, "Knockback", ""));

        lines.InsertRange(Math.Min(1, lines.Count), stats);
    }

    private void AddVelocityLine(float velocity, List<TooltipLine> lines)
    {
        InsertAfterFirstFound(
            lines,
            new TooltipLine(Mod, "Velocity", Language.GetTextValue(TextRoot + "Velocity", Math.Round(velocity, 2))),
            "Knockback", "Speed", "CritChance", "Damage", "Equipable", "ItemName");
    }

    /// <summary>Coins are ammo for the Coin Gun, but the game doesn't show them as such.</summary>
    private void AddCoinLines(Item item, List<TooltipLine> lines)
    {
        if (FindLine(lines, "Damage") == null)
            lines.Insert(Math.Min(1, lines.Count), new TooltipLine(Mod, "Damage", DamageText(item, Player.GetWeaponDamage(item))));

        InsertAfterFirstFound(
            lines,
            new TooltipLine(Mod, "Ammo", Language.GetTextValue("LegacyTooltip.34")),
            "Velocity", "Damage", "ItemName");

        lines.Add(new TooltipLine(Mod, "Material", Language.GetTextValue("LegacyTooltip.36")));
    }

    private void AddWingTimeLine(Item item, List<TooltipLine> lines)
    {
        double flyTime = ItemStats.FlightSeconds(item.wingSlot);
        InsertAfterFirstFound(
            lines,
            new TooltipLine(Mod, "WingTime", Language.GetTextValue(LocalizationRoot + "wingFlyTimeLine.Unit", flyTime)),
            "Equipable", "ItemName");
    }

    /// <summary>Returns the added line, or null if the item doesn't use ammo.</summary>
    private TooltipLine AddAmmoLine(Item item, Item ammo, List<TooltipLine> lines)
    {
        FindLine(lines, "NeedsBait")?.Hide();
        FindLine(lines, "WandConsumes")?.Hide();

        if (ammo == null && item.useAmmo <= 0 && item.fishingPole <= 0 && item.tileWand <= 0)
            return null;

        var ammoLine = new TooltipLine(Mod, "AmmoLine", ammo?.HoverName ?? MissingAmmoText(item));
        if (ammo != null)
            ammoLine.SetColor(RarityColor(ammo.rare));

        lines.Insert(lines.FindLastIndex(l => CanEdit(l) && LinesBeforeAmmo.Contains(l.Name)) + 1, ammoLine);
        return ammoLine;
    }

    private static string MissingAmmoText(Item item)
    {
        string ammoName = item.fishingPole > 0
            ? Language.GetTextValue(LocalizationRoot + "ammoLine.Bait")
            : AmmoTypeNames.TryGetValue(item.useAmmo, out string key)
                ? Language.GetTextValue(LocalizationRoot + "ammoLine." + key)
                : Lang.GetItemNameValue(item.useAmmo > 0 ? item.useAmmo : item.tileWand);

        return Language.GetTextValue(LocalizationRoot + "ammoLine.No", ammoName);
    }

    private void ReplacePriceLine(Item item, List<TooltipLine> lines)
    {
        if (item.IsACoin || item.shopSpecialCurrency >= 0 || FindLine(lines, "SpecialPrice") != null)
            return;

        long price = ItemStats.PriceOfStack(item);
        if (price <= 0)
            return;

        string text = CoinPriceText(price);
        FindLine(lines, "Price")?.Hide();
        lines.Add(new TooltipLine(Mod, "PriceLine", text));
    }

    private static string CoinPriceText(long price)
    {
        (long amount, Color color, int name)[] coins =
        {
            (price / 1_000_000, Colors.CoinPlatinum, 15),
            (price / 10_000 % 100, Colors.CoinGold, 16),
            (price / 100 % 100, Colors.CoinSilver, 17),
            (price % 100, Colors.CoinCopper, 18),
        };

        float pulse = TooltipLineCompat.TooltipPulse(Main.mouseTextColor) / 255f;
        return string.Concat(coins
            .Where(c => c.amount > 0)
            .Select(c => $"[c/{(c.color * pulse).Hex3()}:{c.amount} {Lang.inter[c.name].Value} ]"));
    }

    private void AddModName(Item item, Item ammo, TooltipLine ammoLine, List<TooltipLine> lines, Config config)
    {
        if (config.modNameNextToItemName)
        {
            if (ammoLine != null && ammo?.ModItem != null)
                ammoLine.Text += " - " + ammo.ModItem.Mod.DisplayName;

            TooltipLine name = FindLine(lines, "ItemName");
            if (name != null && item.ModItem != null)
                name.Text += " - " + item.ModItem.Mod.DisplayName;
        }
        else if (config.modNameColor.A != 0 && item.ModItem != null)
        {
            lines.Add(new TooltipLine(Mod, "ModName", item.ModItem.Mod.DisplayName));
        }
    }

    private static string DamageText(Item item, int damage) =>
        Language.GetTextValue(TextRoot + "Damage", damage, item.DamageType.DisplayName.Value.Trim());

    private static void ImproveDamageLine(Item item, int total, List<TooltipLine> lines)
    {
        TooltipLine damage = FindLine(lines, "Damage");
        if (damage != null)
            damage.Text = DamageText(item, total);
    }

    private static void ImproveKnockbackLine(Item item, float? combined, List<TooltipLine> lines)
    {
        TooltipLine knockback = FindLine(lines, "Knockback");
        if (knockback == null)
            return;

        float total = combined ?? Player.GetWeaponKnockback(item);
        knockback.Text = Language.GetTextValue(TextRoot + "Knockback", Math.Round(total, 2));
    }

    private static void ImproveSpeedLine(Item item, List<TooltipLine> lines)
    {
        TooltipLine speed = FindLine(lines, "Speed");
        if (speed == null)
            return;

        if (item.pick > 0)
        {
            speed.Text = Language.GetTextValue(LocalizationRoot + "speedLine.Mining", ItemStats.MiningRate(item));
            return;
        }

        string rate = ItemStats.AttackRate(item);
        if (rate != null)
            speed.Text = Language.GetTextValue(LocalizationRoot + "speedLine.Display", rate);
    }

    /// <summary>Alpha 0 hides a line. White means keep the color the line already has.</summary>
    private static void ApplyLineColors(List<TooltipLine> lines, Config config)
    {
        foreach (TooltipLine line in lines)
        {
            if (!CanEdit(line))
                continue;

            Color? configured = line.IsBadPrefix() ? config.badMod
                : line.IsGoodPrefix() ? config.goodMod
                : config.LineColor(line.Name);

            if (configured is not Color color)
                continue;

            if (color.A == 0)
                line.Hide();
            else if (color != Color.White)
                line.SetColor(color);
        }
    }

    /// <summary>Inserts after the first line that exists out of <paramref name="anchors"/>, or at the top if none do.</summary>
    private static void InsertAfterFirstFound(List<TooltipLine> lines, TooltipLine newLine, params string[] anchors)
    {
        foreach (string anchor in anchors)
        {
            int index = lines.FindIndex(l => l.Name == anchor && CanEdit(l));
            if (index >= 0)
            {
                lines.Insert(index + 1, newLine);
                return;
            }
        }

        lines.Insert(0, newLine);
    }

    private static Color RarityColor(int rare)
    {
        if (rare >= ItemRarityID.Count && RarityLoader.GetRarity(rare) is { } rarity)
            return rarity.RarityColor;

        if (rare is ItemRarityID.Quest or ItemRarityID.Gray or >= ItemRarityID.Blue and <= ItemRarityID.Purple)
            return ItemRarity.GetColor(rare);

        byte pulse = TooltipLineCompat.TooltipPulse(Main.mouseTextColor);
        return new Color(pulse, pulse, pulse, pulse);
    }
}
