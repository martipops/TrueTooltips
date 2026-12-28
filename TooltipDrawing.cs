using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.ObjectModel;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI.Chat;

namespace TrueTooltips;

internal partial class TooltipGlobalItem
{
    // Extra width per line, kept so tooltip widths stay as they have always been.
    private const int TextWidthPadding = 10;

    // Size in pixels of the corners in the panel textures.
    private const int PanelCornerSize = 10;

    public override bool PreDrawTooltip(Item item, ReadOnlyCollection<TooltipLine> lines, ref int x, ref int y)
    {
        Config config = Config;

        // Item textures load on demand, so this one might not be available yet.
        Main.instance.LoadItem(item.type);
        Texture2D texture = TextureAssets.Item[item.type].Value;
        Rectangle frame = Main.itemAnimations[item.type]?.GetFrame(texture) ?? texture.Frame();

        int textWidth = 0;
        int textHeight = -config.spacing;
        foreach (TooltipLine line in lines)
        {
            Vector2 size = ChatManager.GetStringSize(FontAssets.MouseText.Value, line.Text, Vector2.One);
            textWidth = Math.Max(textWidth, (int)size.X + TextWidthPadding);
            textHeight += (int)size.Y + config.spacing;
        }

        // The icon box is a square, large enough for the sprite plus its border padding.
        int iconSize = Math.Max(Math.Max(frame.Width, frame.Height), config.spriteMin);
        int borderPadding = config.spriteBorder ? config.spriteBorderPadding : 0;
        int iconBoxSize = config.sprite ? iconSize + borderPadding * 2 : 0;
        int textOffsetX = config.sprite ? iconBoxSize + config.spriteTextPadding : 0;

        int panelWidth = config.paddingLeft + textOffsetX + textWidth + config.paddingRight;
        int panelHeight = config.paddingTop + Math.Max(textHeight, iconBoxSize) + config.paddingBottom;

        // If the panel is bigger than the screen, keep its top left corner visible.
        int panelX = Math.Max(0, Math.Min(x + config.x, Main.screenWidth - panelWidth));
        int panelY = Math.Max(0, Math.Min(y + config.y, Main.screenHeight - panelHeight));

        DrawPanel(new Rectangle(panelX, panelY, panelWidth, panelHeight), config.bgColor, config.borderColor);

        if (config.sprite)
        {
            int boxX = panelX + config.paddingLeft;
            int boxY = panelY + config.paddingTop;

            if (config.spriteBorder)
                DrawPanel(new Rectangle(boxX, boxY, iconBoxSize, iconBoxSize), config.spritebgColor, config.borderColor);

            var spritePosition = new Vector2(
                boxX + borderPadding + (iconSize - frame.Width) / 2,
                boxY + borderPadding + (iconSize - frame.Height) / 2);

            // Same as how the game draws items in inventory slots: tinted items like Gel need a second pass.
            Main.spriteBatch.Draw(texture, spritePosition, frame, item.GetAlpha(Color.White));
            if (item.color != default)
                Main.spriteBatch.Draw(texture, spritePosition, frame, item.GetColor(Color.White));
        }

        x = panelX + config.paddingLeft + textOffsetX;
        y = panelY + config.paddingTop;
        return true;
    }

    public override bool PreDrawTooltipLine(Item item, DrawableTooltipLine line, ref int yOffset)
    {
        if (Config.spacing != 0)
            yOffset = Config.spacing;

        return true;
    }

    private static void DrawPanel(Rectangle area, Color fill, Color border)
    {
        area.Width = Math.Max(area.Width, PanelCornerSize * 2);
        area.Height = Math.Max(area.Height, PanelCornerSize * 2);

        DrawNineSlice(ModContent.Request<Texture2D>("TrueTooltips/Assets/InvBgInner").Value, area, fill);
        DrawNineSlice(ModContent.Request<Texture2D>("TrueTooltips/Assets/InvBgBorder").Value, area, border);
    }

    /// <summary>Stretches a texture over an area while keeping its corners sharp.</summary>
    private static void DrawNineSlice(Texture2D texture, Rectangle area, Color color)
    {
        const int corner = PanelCornerSize;
        color = Color.FromNonPremultiplied(color.R, color.G, color.B, color.A);

        int[] screenX = { area.Left, area.Left + corner, area.Right - corner };
        int[] screenY = { area.Top, area.Top + corner, area.Bottom - corner };
        int[] sourceX = { 0, corner, texture.Width - corner };
        int[] sourceY = { 0, corner, texture.Height - corner };
        int[] width = { corner, area.Width - corner * 2, corner };
        int[] height = { corner, area.Height - corner * 2, corner };

        for (int column = 0; column < 3; column++)
        {
            for (int row = 0; row < 3; row++)
            {
                var destination = new Rectangle(screenX[column], screenY[row], width[column], height[row]);
                var source = new Rectangle(sourceX[column], sourceY[row], corner, corner);
                Main.spriteBatch.Draw(texture, destination, source, color);
            }
        }
    }
}
