using Microsoft.Xna.Framework;
using MonoMod.Cil;
using System;
using Terraria;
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

    // Only change what the item tooltip reads, never the saved setting or cursor color.
    public static void CustomizeItemTooltip(ILContext context)
    {
        var cursor = new ILCursor(context);
        if (cursor.TryGotoNext(MoveType.After, i => i.MatchLdsfld<Main>(nameof(Main.SettingsEnabled_OpaqueBoxBehindTooltips))))
            cursor.EmitDelegate<Func<bool, bool>>(_ => false);

        cursor.Index = 0;
        while (cursor.TryGotoNext(MoveType.After, i => i.MatchLdsfld<Main>(nameof(Main.mouseTextColor))))
            cursor.EmitDelegate<Func<byte, byte>>(TooltipPulse);
    }

    public static Item ChooseAmmo(Player player, Item weapon) => player.ChooseAmmo(weapon);

    public static void SetColor(this TooltipLine line, Color color) => line.OverrideColor = color;

    public static bool IsGoodPrefix(this TooltipLine line) => line.IsModifier && !line.IsModifierBad;

    public static bool IsBadPrefix(this TooltipLine line) => line.IsModifier && line.IsModifierBad;
}
