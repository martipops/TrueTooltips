using Terraria.ModLoader;

namespace TrueTooltips;

public class TrueTooltips : Mod
{
    public override void Load() => TooltipLineCompat.Load();
}
