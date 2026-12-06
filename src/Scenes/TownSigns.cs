// 261205_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheLight.Data;

namespace TheLight.Scenes;

/// <summary>Draws hanging signs with lettering, wood boards and iron brackets.</summary>
internal sealed class TownSigns : IDisposable
{
    private readonly TownSign[] _signs;
    private readonly UiFont _font;
    private readonly Texture2D _pixel;

    /// <summary>Loads the sign lettering and a texture for the boards and brackets.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="data">The AppData loader.</param>
    /// <param name="signs">The signs to draw.</param>
    public TownSigns(GraphicsDevice device, GameData data, TownSign[] signs)
    {
        _signs = signs;
        _font = new UiFont(device, data, "Game/Fonts/UiFont.json");
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <summary>Draws the signs in the artwork batch, before weather passes over them.</summary>
    /// <param name="sprites">The active town sprite batch.</param>
    /// <param name="area">The fitted artwork rectangle.</param>
    /// <param name="artSize">The source artwork size.</param>
    /// <param name="lighting">The current time-of-day tint.</param>
    public void Draw(SpriteBatch sprites, Rectangle area, Point artSize, Color lighting)
    {
        Vector2 scale = new(area.Width / (float)artSize.X, area.Height / (float)artSize.Y);
        Color iron = Tint(new Color(45, 39, 30), lighting);
        Color edge = Tint(new Color(68, 44, 27), lighting);
        Color wood = Tint(new Color(105, 74, 47), lighting);
        Color seam = Tint(new Color(93, 62, 38), lighting);
        Color trim = Tint(new Color(147, 106, 65), lighting);
        Color letters = Tint(new Color(247, 222, 167), lighting);

        foreach (TownSign sign in _signs)
        {
            Vector2 origin = area.Location.ToVector2() + new Vector2(sign.X, sign.Y) * scale;
            Fill(-8, -19, 103, 4, iron);
            Fill(-8, -22, 5, 19, iron);
            Fill(10, -16, 3, 18, iron);
            Fill(79, -16, 3, 18, iron);
            Fill(3, 4, 92, 50, Color.Black * 0.43f);
            Fill(0, 0, 92, 50, edge);
            Fill(3, 3, 86, 44, wood);
            Fill(4, 3, 84, 1, trim);
            Fill(4, 25, 84, 1, seam);
            Fill(6, 6, 3, 3, iron);
            Fill(83, 6, 3, 3, iron);
            _font.DrawInked(sprites, sign.Name, origin + new Vector2(46, 15) * scale, 16 * scale.Y, letters);
            _font.DrawInked(sprites, sign.Building, origin + new Vector2(46, 35) * scale, 15 * scale.Y, letters);

            void Fill(int x, int y, int width, int height, Color color) =>
                sprites.Draw(_pixel, origin + new Vector2(x, y) * scale, null, color, 0, Vector2.Zero,
                    new Vector2(width, height) * scale, SpriteEffects.None, 0);
        }
    }

    /// <summary>Applies the same channel tint used for the town painting.</summary>
    /// <param name="color">The sign color.</param>
    /// <param name="light">The current town tint.</param>
    /// <returns>The lit sign color.</returns>
    private static Color Tint(Color color, Color light) =>
        new(color.R * light.R / 255, color.G * light.G / 255, color.B * light.B / 255);

    /// <inheritdoc/>
    public void Dispose()
    {
        _font.Dispose();
        _pixel.Dispose();
    }
}
