using Terraria;
using Terraria.ModLoader;

namespace TrueTooltips;

public class TrueTooltips : Mod
{
    public override void Load() => IL_Main.MouseText_DrawItemTooltip += TooltipLineCompat.CustomizeItemTooltip;
}
