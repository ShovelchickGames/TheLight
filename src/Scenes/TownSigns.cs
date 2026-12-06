// 261205_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheLight.Data;

namespace TheLight.Scenes;

/// <summary>Draws wooden signboards suspended from iron arms on freestanding timber posts.</summary>
internal sealed class TownSigns : IDisposable
{
    private readonly TownSign[] _signs;
    private readonly UiFont _font;
    private readonly Texture2D _pixel;
    private readonly Texture2D _wood;

    /// <summary>Loads the sign lettering and a texture for the posts, boards, and hardware.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="data">The AppData loader.</param>
    /// <param name="signs">The signs to draw.</param>
    public TownSigns(GraphicsDevice device, GameData data, TownSign[] signs)
    {
        _signs = signs;
        _font = new UiFont(device, data, "Game/Fonts/UiFont.json");
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData([Color.White]);
        _wood = CreateWeatheredWood(device);
    }

    /// <summary>Creates the faded grain, worn edges and chipped finish of a weathered board.</summary>
    /// <param name="device">The graphics device.</param>
    /// <returns>The reusable signboard texture.</returns>
    private static Texture2D CreateWeatheredWood(GraphicsDevice device)
    {
        const int width = 80;
        const int height = 78;
        var pixels = new Color[width * height];
        var random = new Random(3147);
        for (int y = 0; y < height; y++)
        {
            float row = random.NextSingle();
            for (int x = 0; x < width; x++)
            {
                float knotX = (x - 57) * 0.21f;
                float knotY = (y - 26) * 0.53f;
                float knot = MathF.Sqrt(knotX * knotX + knotY * knotY);
                float grain = MathF.Sin(y * 2.7f + MathF.Sin(x * 0.078f) * 1.8f);
                float tone = MathHelper.Clamp(0.43f + grain * 0.12f + row * 0.15f +
                    random.NextSingle() * 0.16f - 0.22f * MathF.Exp(-knot * 0.52f), 0, 1);
                Color wood = Color.Lerp(new Color(80, 56, 37), new Color(158, 124, 82), tone);
                int edge = Math.Min(Math.Min(x, width - 1 - x), Math.Min(y, height - 1 - y));
                int leftChip = (int)(2 + 1.6f * MathF.Sin(y * 0.83f) + 1.1f * MathF.Sin(y * 2.2f));
                int rightChip = (int)(2 + 1.6f * MathF.Sin(y * 0.69f + 2) + 1.1f * MathF.Sin(y * 2.7f));
                if (x < leftChip || x >= width - rightChip)
                    continue;

                pixels[y * width + x] = (edge <= 2 && random.NextSingle() < 0.45f) ||
                    x == leftChip || x == width - rightChip - 1
                    ? Color.Lerp(wood, new Color(183, 151, 107), 0.48f)
                    : wood;
            }
        }

        var texture = new Texture2D(device, width, height);
        texture.SetData(pixels);
        return texture;
    }

    /// <summary>Draws the signs over the painting, before weather passes over them.</summary>
    /// <param name="sprites">The town sprite batch, closed on entry.</param>
    /// <param name="area">The fitted artwork rectangle.</param>
    /// <param name="artSize">The source artwork size.</param>
    /// <param name="lighting">The current time-of-day tint.</param>
    /// <param name="windTime">The animation time during wind or a thunderstorm.</param>
    public void Draw(SpriteBatch sprites, Rectangle area, Point artSize, Color lighting, double? windTime)
    {
        Vector2 scale = new(area.Width / (float)artSize.X, area.Height / (float)artSize.Y);
        Color iron = Tint(new Color(39, 41, 37), lighting);
        Color ironShade = Tint(new Color(26, 27, 25), lighting);
        Color ironHighlight = Tint(new Color(88, 90, 81), lighting);
        Color timber = Tint(new Color(104, 72, 42), lighting);
        Color timberShade = Tint(new Color(58, 40, 26), lighting);
        Color panelEdge = Tint(new Color(77, 51, 32), lighting);
        Color panelHighlight = Tint(new Color(164, 123, 76), lighting);
        const float postHeight = 212.5f;
        const int postTop = -24;
        const float ground = postTop + postHeight;

        foreach (TownSign sign in _signs)
        {
            const int armLength = 110;
            int mount = sign.ProjectsLeft ? armLength : 0;
            int board = sign.ProjectsLeft ? 6 : 22;
            var perspective = Matrix.Identity;
            perspective.M12 = sign.Slope;
            Matrix transform = Matrix.CreateTranslation(-mount, -ground, 0) * perspective *
                Matrix.CreateScale(scale.X * sign.Scale, scale.Y * sign.Scale, 1) *
                Matrix.CreateTranslation(area.X + sign.X * scale.X, area.Y + sign.Y * scale.Y, 0);
            sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: transform);

            Fill(mount - 9, ground - 2, 32, 5, Color.Black * 0.32f);
            Fill(mount - 8, postTop, 16, postHeight, timberShade);
            Fill(mount - 7, postTop, 11, postHeight - 1, timber);
            Fill(mount - 6, postTop + 2, 2, postHeight - 7, panelHighlight);
            Fill(mount, 17, 1, ground - 26, timberShade);
            Fill(mount - 7, postTop, 13, 2, panelHighlight);

            // The arm is bolted to the post, and the straps overlap the board face.
            Fill(mount - 5, -10, 12, 27, Color.Black * 0.35f);
            Fill(mount - 7, -14, 12, 27, iron);
            Fill(mount - 6, -13, 2, 24, ironHighlight);
            Fill(mount - 3, -10, 3, 3, ironShade);
            Fill(mount - 3, 7, 3, 3, ironShade);
            Fill(0, -4, armLength, 8, ironShade);
            Fill(0, -3, armLength, 5, iron);
            Fill(1, -3, armLength - 2, 1, ironHighlight);
            Fill(sign.ProjectsLeft ? -2 : armLength - 2, -2, 4, 4, iron);
            sprites.End();

            // Keep the hinge line on the arm while the bottom of the sign swings in the gusts.
            var swing = Matrix.Identity;
            if (windTime is { } seconds)
            {
                float angle = (float)(Math.Sin(seconds * 2.3 + sign.X * 0.013) * 0.27 +
                    Math.Sin(seconds * 3.2 + sign.Y * 0.021) * 0.09);
                swing.M21 = MathF.Sin(angle) * 0.48f;
                swing.M22 = MathF.Cos(angle);
            }

            Matrix boardTransform = swing * transform;
            _font.SetTransform(boardTransform);
            sprites.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: boardTransform);
            const float boardTop = 15;
            const float boardHeight = 78.75f;
            sprites.Draw(_wood, new Vector2(board + 1, boardTop + 2), null, panelEdge, 0, Vector2.Zero,
                new Vector2(1, (boardHeight - 2) / _wood.Height), SpriteEffects.None, 0);
            sprites.Draw(_wood, new Vector2(board, boardTop), null, lighting, 0, Vector2.Zero,
                new Vector2(1, (boardHeight - 2) / _wood.Height), SpriteEffects.None, 0);
            Fill(board + 2, 51, 76, 1, panelEdge);
            Fill(board + 2, 52, 76, 1, panelHighlight);
            Fill(board + 6, 25, 27, 1, panelHighlight * 0.46f);
            Fill(board + 53, 31, 22, 1, timberShade * 0.46f);
            Fill(board + 8, 75, 38, 1, timberShade * 0.52f);
            Fill(board + 52, 83, 20, 1, panelHighlight * 0.46f);
            Fill(board + 9, -6, 7, 26, ironShade);
            Fill(board + 64, -6, 7, 26, ironShade);
            Fill(board + 9, -5, 2, 24, ironHighlight);
            Fill(board + 64, -5, 2, 24, ironHighlight);

            if (sign.Emblem == TownSignEmblem.None)
            {
                Letter(sign.Name, 37, 18.75f);
                Letter(sign.Building, 65, 17.5f);
            }
            else
            {
                DrawEmblem(sprites, sign.Emblem, new Vector2(board + 10, boardTop + 8));
            }
            sprites.End();

            void Letter(string text, float y, float size)
            {
                const float letteringWidth = 74;
                float width = _font.Width(text, size);
                float fittedSize = width > letteringWidth ? size * letteringWidth / width : size;
                _font.DrawInked(sprites, text, new Vector2(board + 40, y), fittedSize, Color.White);
            }

            void Fill(float x, float y, float width, float height, Color color) =>
                sprites.Draw(_pixel, new Vector2(x, y), null, color, 0, Vector2.Zero,
                    new Vector2(width, height), SpriteEffects.None, 0);
        }

    }

    /// <summary>Draws a white outline emblem in the wooden panel's local coordinates.</summary>
    /// <param name="sprites">The active, transformed sign batch.</param>
    /// <param name="emblem">The requested sign symbol.</param>
    /// <param name="origin">The top-left of the emblem within the panel.</param>
    private void DrawEmblem(SpriteBatch sprites, TownSignEmblem emblem, Vector2 origin)
    {
        switch (emblem)
        {
            case TownSignEmblem.Stein:
                Path([(11, 13), (40, 13), (39, 48), (35, 53), (16, 53), (12, 48), (11, 13)]);
                Path([(40, 21), (46, 19), (53, 22), (55, 28), (54, 37), (50, 43), (39, 44)]);
                Path([(40, 28), (46, 25), (49, 28), (49, 35), (46, 38), (40, 38)]);
                Path([(9, 13), (13, 9), (22, 8), (24, 4), (29, 4), (31, 8), (39, 9), (42, 13)]);
                Path([(20, 22), (20, 45)]);
                Path([(31, 22), (31, 45)]);
                break;
            case TownSignEmblem.Bed:
                Path([(6, 49), (6, 14), (8, 12), (12, 12), (14, 15), (14, 25), (49, 25), (55, 30),
                    (55, 49), (50, 49), (50, 43), (11, 43), (11, 49), (6, 49)]);
                Path([(14, 35), (54, 35)]);
                Path([(15, 25), (16, 20), (19, 18), (27, 18), (31, 21), (32, 25)]);
                Path([(35, 26), (35, 35)]);
                break;
            case TownSignEmblem.CelticCross:
                Path([(26, 4), (36, 4), (36, 19), (49, 19), (49, 29), (36, 29), (36, 54),
                    (26, 54), (26, 29), (13, 29), (13, 19), (26, 19), (26, 4)]);
                Path([(26, 11), (21, 12), (17, 15), (15, 19)]);
                Path([(36, 11), (41, 12), (45, 15), (47, 19)]);
                Path([(15, 29), (18, 34), (22, 37), (26, 38)]);
                Path([(47, 29), (44, 34), (40, 37), (36, 38)]);
                break;
            case TownSignEmblem.CrossedSwords:
                Sword(mirror: false);
                Sword(mirror: true);
                break;
            case TownSignEmblem.Shield:
                Path([(9, 12), (20, 11), (30, 6), (40, 11), (51, 12), (50, 28), (47, 38),
                    (41, 46), (30, 54), (19, 46), (13, 38), (10, 28), (9, 12)]);
                break;
            case TownSignEmblem.Potion:
                Path([(23, 6), (37, 6), (37, 13), (34, 13), (34, 22), (45, 31), (50, 41),
                    (48, 49), (42, 54), (18, 54), (12, 49), (10, 41), (15, 31), (26, 22),
                    (26, 13), (23, 13), (23, 6)]);
                Path([(13, 37), (21, 35), (30, 39), (39, 42), (48, 39)]);
                break;
        }

        void Sword(bool mirror)
        {
            Path([(48, 5), (56, 3), (55, 12), (30, 41), (24, 36), (48, 5)], mirror);
            Path([(20, 33), (33, 44)], mirror);
            Path([(24, 37), (15, 47), (20, 52), (29, 42)], mirror);
            Path([(14, 46), (11, 49), (17, 55), (20, 52)], mirror);
        }

        void Path(ReadOnlySpan<(int X, int Y)> points, bool mirror = false)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                var start = new Vector2(mirror ? 61 - a.X : a.X, a.Y);
                var end = new Vector2(mirror ? 61 - b.X : b.X, b.Y);
                Vector2 delta = end - start;
                sprites.Draw(_pixel, origin + start, null, Color.White, MathF.Atan2(delta.Y, delta.X),
                    new Vector2(0, 0.5f), new Vector2(delta.Length() + 0.6f, 2.8f), SpriteEffects.None, 0);
            }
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
        _wood.Dispose();
        _pixel.Dispose();
    }
}
