// 261206_code
// 261206_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TheLight.Scenes;

/// <summary>Animates squirrels crossing between the wooded verges of the entrance road.</summary>
internal sealed class TownWildlife : IDisposable
{
    private const int Width = 34;
    private const int Height = 22;
    private const float CrossingSeconds = 3.2f;
    private readonly Texture2D[] _frames;
    private float _wait = Random.Shared.NextSingle() * 8 + 7;
    private float _crossing = -1;
    private bool _reverse;
    private float _laneOffset;

    /// <summary>Builds four poses for the squirrel’s running gait.</summary>
    /// <param name="device">The graphics device.</param>
    public TownWildlife(GraphicsDevice device)
    {
        _frames = [.. Enumerable.Range(0, 4).Select(frame => MakeFrame(device, frame))];
    }

    /// <summary>Waits between crossings and clears the road when Daytime ends.</summary>
    /// <param name="elapsed">The elapsed game time.</param>
    /// <param name="enabled">Whether squirrels are active.</param>
    public void Update(TimeSpan elapsed, bool enabled)
    {
        if (!enabled)
        {
            if (_crossing >= 0)
                _wait = Random.Shared.NextSingle() * 8 + 7;
            _crossing = -1;
            return;
        }

        float seconds = (float)elapsed.TotalSeconds;
        if (_crossing >= 0)
        {
            _crossing += seconds;
            if (_crossing >= CrossingSeconds)
            {
                _crossing = -1;
                _wait = Random.Shared.NextSingle() * 18 + 13;
            }
            return;
        }

        _wait -= seconds;
        if (_wait <= 0)
        {
            _reverse = Random.Shared.Next(2) == 0;
            _laneOffset = Random.Shared.NextSingle() * 18 - 9;
            _crossing = 0;
        }
    }

    /// <summary>Draws the squirrel as it emerges, crosses the cobbles and disappears into the woods.</summary>
    /// <param name="sprites">The open town sprite batch.</param>
    /// <param name="area">The fitted artwork bounds.</param>
    /// <param name="artSize">The original artwork size.</param>
    /// <param name="tint">The current town lighting tint.</param>
    public void Draw(SpriteBatch sprites, Rectangle area, Point artSize, Color tint)
    {
        if (_crossing < 0)
            return;

        float progress = _crossing / CrossingSeconds;
        float along = _reverse ? 1 - progress : progress;
        float cover = MathHelper.SmoothStep(0, 1, Math.Min(progress, 1 - progress) / 0.12f);
        float footfall = MathF.Abs(MathF.Sin(_crossing * 20));
        Vector2 scale = new(area.Width / (float)artSize.X, area.Height / (float)artSize.Y);
        Vector2 point = area.Location.ToVector2() +
            new Vector2(MathHelper.Lerp(637, 1040, along),
                MathHelper.Lerp(870, 900, along) + MathF.Sin(along * MathF.PI) * 10 + _laneOffset) * scale;
        Texture2D frame = _frames[(int)(_crossing * 15) % _frames.Length];
        sprites.Draw(frame, point - new Vector2(0, footfall * 2.3f) * scale, null, tint * cover, 0,
            new Vector2(Width / 2f, Height - 2), scale * 0.87f,
            _reverse ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }

    /// <summary>Paints a small russet squirrel silhouette with a raised brush tail.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="frame">The running pose.</param>
    /// <returns>The squirrel texture.</returns>
    private static Texture2D MakeFrame(GraphicsDevice device, int frame)
    {
        var pixels = new Color[Width * Height];
        Color fur = new(112, 65, 38);
        Color rust = new(158, 92, 51);
        Color dark = new(65, 41, 28);
        float reach = frame switch { 0 => 3, 1 => 0, 2 => -2, _ => 1 };
        Ellipse(8, 6.5f + frame % 2, 6.5f, 5.6f, rust);
        Ellipse(5, 10, 3.8f, 4.4f, fur);
        Ellipse(11, 12, 4.3f, 3.5f, fur);
        Ellipse(18, 15, 7.8f, 4.5f, fur);
        Ellipse(19, 16.5f, 5.8f, 2.4f, new Color(128, 87, 56));
        Ellipse(25.5f, 12.5f, 4.4f, 3.6f, rust);
        Ellipse(24, 9, 1.5f, 2.7f, fur);
        Ellipse(29, 13.5f, 2.7f, 1.9f, fur);
        Ellipse(28, 12, 0.9f, 0.9f, dark);
        Ellipse(15 - reach, 18.6f, 3.3f, 1.3f, dark);
        Ellipse(24 + reach, 18.8f, 2.9f, 1.1f, dark);

        var texture = new Texture2D(device, Width, Height);
        texture.SetData(pixels);
        return texture;

        void Ellipse(float x, float y, float rx, float ry, Color color)
        {
            for (int row = 0; row < Height; row++)
            for (int column = 0; column < Width; column++)
            {
                float dx = (column + 0.5f - x) / rx;
                float dy = (row + 0.5f - y) / ry;
                float edge = MathHelper.Clamp((1 - dx * dx - dy * dy) * 2.6f, 0, 1);
                if (edge > 0)
                    pixels[row * Width + column] = color * edge;
            }
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (Texture2D frame in _frames)
            frame.Dispose();
    }
}
