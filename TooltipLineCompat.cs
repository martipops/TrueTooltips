using Microsoft.Xna.Framework;
using MonoMod.Cil;
using System;
using Terraria;
using Terraria.GameContent.UI;
using Terraria.ModLoader;

namespace TrueTooltips;

/// <summary>
/// The version layer: anything that can't compile on both 1.4.4 and 1.4.5 goes here, so all other files stay identical.
/// Mods are built separately per Terraria version, so the 1.4.4 and 1.4.5 git branches each have their own copy of this file.
/// </summary>
internal static class TooltipLineCompat
{
    public static byte TooltipPulse(byte pulse) =>
        ModContent.GetInstance<Config>().textPulse ? pulse : byte.MaxValue;

    public static void Load()
    {
        IL_Main.MouseText_DrawItemTooltip += CustomizeItemTooltip;
        // Single-coin currencies bake the pulse into a color tag before the line is drawn.
        IL_CustomCurrencySingleCoin.GetPriceText += ApplyTextPulse;
    }

    private static void CustomizeItemTooltip(ILContext context)
    {
        var cursor = new ILCursor(context);
        if (cursor.TryGotoNext(MoveType.After, i => i.MatchLdsfld<Main>(nameof(Main.SettingsEnabled_OpaqueBoxBehindTooltips))))
            cursor.EmitDelegate<Func<bool, bool>>(_ => false);

        ApplyTextPulse(context);
    }

    private static void ApplyTextPulse(ILContext context)
    {
        var cursor = new ILCursor(context);
        while (cursor.TryGotoNext(MoveType.After, i => i.MatchLdsfld<Main>(nameof(Main.mouseTextColor))))
            cursor.EmitDelegate<Func<byte, byte>>(TooltipPulse);
    }

    public static Item ChooseAmmo(Player player, Item weapon) => player.ChooseAmmo(weapon);

    public static void SetColor(this TooltipLine line, Color color) => line.OverrideColor = color;

    public static bool IsGoodPrefix(this TooltipLine line) => line.IsModifier && !line.IsModifierBad;

    public static bool IsBadPrefix(this TooltipLine line) => line.IsModifier && line.IsModifierBad;
}
