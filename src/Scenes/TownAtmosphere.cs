// 261205_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheLight.Data;

namespace TheLight.Scenes;

/// <summary>Animates chimney smoke, well mist, and the temple bell.</summary>
internal sealed class TownAtmosphere : IDisposable
{
    private const int PuffsPerChimney = 18;
    private readonly RasterizerState _clip = new() { ScissorTestEnable = true };
    private readonly Texture2D _smoke;
    private readonly TownChimney[] _chimneys;
    private readonly int[] _order;
    private readonly Texture2D? _bell;
    private readonly Texture2D? _alcove;
    private readonly Rectangle _bellArea;
    private readonly TownWellMist? _well;
    private double _mistElapsed;
    private int _active;
    private double _elapsed;

    /// <summary>Builds a smoke texture and, when configured, separates the bell from its alcove.</summary>
    /// <param name="art">The unlit town artwork.</param>
    /// <param name="chimneys">The chimney flue locations.</param>
    /// <param name="bell">The bell's artwork bounds.</param>
    /// <param name="well">The optional origin and ground level for the well mist.</param>
    public TownAtmosphere(Texture2D art, TownChimney[] chimneys, ButtonBox? bell, TownWellMist? well)
    {
        if (well is not null && (!art.Bounds.Contains(well.X, well.Y) ||
            !art.Bounds.Contains(well.X, well.GroundY) || well.GroundY <= well.Y))
            throw new InvalidDataException("Game/Town/Town.json: wellMist must start above its ground position inside the artwork.");

        _well = well;
        _chimneys = chimneys;
        _order = Enumerable.Range(0, chimneys.Length).ToArray();
        const int size = 48;
        _smoke = new Texture2D(art.GraphicsDevice, size, size);
        var haze = new Color[size * size];
        for (int i = 0; i < haze.Length; i++)
        {
            float x = (i % size + 0.5f) * 2 / size - 1;
            float y = (i / size + 0.5f) * 2 / size - 1;
            float cloud = 1 - MathF.Sqrt(x * x + y * y);
            float variation = 0.82f + MathF.Sin(x * 9 + y * 7) * 0.13f;
            haze[i] = Color.White * (MathF.Max(0, cloud) * variation);
        }
        _smoke.SetData(haze);

        if (bell is null)
            return;

        _bellArea = bell.Bounds;
        if (_bellArea.Width <= 0 || _bellArea.Height <= 0 || !art.Bounds.Contains(_bellArea))
            throw new InvalidDataException("Game/Town/Town.json: bell must fit inside the town artwork.");

        var original = new Color[_bellArea.Width * _bellArea.Height];
        art.GetData(0, _bellArea, original, 0, original.Length);
        var silhouette = new Color[original.Length];
        var alcove = new Color[original.Length];
        for (int y = 0; y < _bellArea.Height; y++)
        {
            for (int x = 0; x < _bellArea.Width; x++)
            {
                float down = (y + 0.5f) / _bellArea.Height;
                float across = MathF.Abs((x + 0.5f) * 2 / _bellArea.Width - 1);
                float width = 0.24f + down * 0.88f;
                float edge = MathHelper.Clamp((width - across) * 8, 0, 1);
                int i = y * _bellArea.Width + x;
                silhouette[i] = original[i] * edge;
                alcove[i] = new Color(43, 38, 30) * edge;
            }
        }

        _bell = new Texture2D(art.GraphicsDevice, _bellArea.Width, _bellArea.Height);
        _bell.SetData(silhouette);
        _alcove = new Texture2D(art.GraphicsDevice, _bellArea.Width, _bellArea.Height);
        _alcove.SetData(alcove);
    }

    /// <summary>Restarts the smoke animation and selects which chimneys smoke for the new time of day.</summary>
    /// <param name="lighting">The new time of day.</param>
    public void Enter(TownLighting lighting)
    {
        _elapsed = 0;
        Random.Shared.Shuffle(_order);
        _active = lighting.Smoke switch
        {
            TownSmokeMode.Half => _chimneys.Length / 2,
            TownSmokeMode.Few => Math.Min(2, _chimneys.Length / 3),
            TownSmokeMode.All => _chimneys.Length,
            _ => 0
        };
    }

    /// <summary>Reports whether the selected chimney is emitting smoke.</summary>
    /// <param name="chimney">The chimney's zero-based configuration index.</param>
    /// <returns>Whether its fire is burning.</returns>
    public bool IsSmoking(int chimney) => _order.AsSpan(0, _active).Contains(chimney);

    /// <summary>Advances the smoke and mist animations.</summary>
    /// <param name="elapsed">Time since the previous update.</param>
    public void Update(TimeSpan elapsed)
    {
        _elapsed += elapsed.TotalSeconds;
        _mistElapsed += elapsed.TotalSeconds;
    }

    /// <summary>Draws the active chimney plumes, well mist and bell swing.</summary>
    /// <param name="sprites">The town sprite batch, closed on entry.</param>
    /// <param name="area">The displayed artwork bounds.</param>
    /// <param name="artSize">The original artwork size.</param>
    /// <param name="lighting">The current time-of-day settings.</param>
    /// <param name="wind">How far the smoke bends downwind.</param>
    /// <param name="chimeAge">Seconds since the latest bell strike.</param>
    public void Draw(SpriteBatch sprites, Rectangle area, Point artSize, TownLighting lighting, float wind, double chimeAge)
    {
        GraphicsDevice device = _smoke.GraphicsDevice;
        Rectangle previousScissor = device.ScissorRectangle;
        RasterizerState previousRasterizer = device.RasterizerState;
        Viewport view = device.Viewport;
        var scissor = new Rectangle(area.X + view.X, area.Y + view.Y, area.Width, area.Height);
        device.ScissorRectangle = Rectangle.Intersect(view.Bounds, scissor);
        sprites.Begin(samplerState: SamplerState.LinearClamp, rasterizerState: _clip);

        var scale = new Vector2(area.Width / (float)artSize.X, area.Height / (float)artSize.Y);
        Vector2 origin = area.Location.ToVector2();
        var center = new Vector2(_smoke.Width / 2f);
        var color = Color.Lerp(new Color(188, 188, 184), lighting.Tint, 0.30f);
        for (int i = 0; i < _active; i++)
        {
            TownChimney chimney = _chimneys[_order[i]];
            for (int puff = PuffsPerChimney - 1; puff >= 0; puff--)
            {
                double time = _elapsed / 5.1 + (double)puff / PuffsPerChimney + chimney.X * 0.013;
                float age = (float)(time - Math.Floor(time));
                float gust = (float)Math.Sin(_elapsed * 1.7 + age * 4 + chimney.X);
                float drift = (13 + wind * (119 + gust * 26)) * age * age;
                var point = new Vector2(chimney.X + drift + gust * age * 12, chimney.Y - age * (101 - wind * 34));
                float width = 10 + age * (39 + gust * 8);
                float birth = MathHelper.Clamp(age * 16, 0, 1);
                float fade = 1 - MathHelper.SmoothStep(0, 1, (age - 0.5f) * 2);
                float opacity = birth * fade * (0.47f - age * 0.17f);
                sprites.Draw(_smoke, origin + point * scale, null, color * opacity, 0, center,
                    scale * (width / _smoke.Width), SpriteEffects.None, 0);
            }
        }

        if (chimeAge < 3.6 && _bell is { } bell && _alcove is { } alcove)
        {
            Vector2 corner = origin + _bellArea.Location.ToVector2() * scale;
            var pivot = new Vector2(bell.Width / 2f, 2);
            float ageOfChime = (float)chimeAge;
            float angle = MathF.Sin(ageOfChime * 8.5f) * (1 - ageOfChime / 3.6f) * 0.36f;
            sprites.Draw(alcove, corner, null, lighting.Tint, 0, Vector2.Zero, scale, SpriteEffects.None, 0);
            sprites.Draw(bell, corner + pivot * scale, null, lighting.Tint, angle, pivot, scale, SpriteEffects.None, 0);
        }

        if (_well is { } well)
            DrawMist(sprites, origin, scale, well, wind, glow: 0);

        sprites.End();
        if (_well is { } glowingWell && lighting.MistGlow > 0)
        {
            sprites.Begin(samplerState: SamplerState.LinearClamp, rasterizerState: _clip, blendState: BlendState.Additive);
            DrawMist(sprites, origin, scale, glowingWell, wind, MathHelper.Clamp(lighting.MistGlow, 0, 1));
            sprites.End();
        }

        device.RasterizerState = previousRasterizer;
        device.ScissorRectangle = previousScissor;
    }

    /// <summary>Draws wisps that fall over the well rim, spread across the stones, and evaporate.</summary>
    /// <param name="sprites">The open mist batch.</param>
    /// <param name="origin">The viewport location of the artwork.</param>
    /// <param name="scale">The artwork-to-viewport scale.</param>
    /// <param name="well">The well opening and ground position.</param>
    /// <param name="wind">The wind strength.</param>
    /// <param name="glow">Zero draws visible mist; positive values draw its additive light.</param>
    private void DrawMist(SpriteBatch sprites, Vector2 origin, Vector2 scale, TownWellMist well, float wind, float glow)
    {
        const int wisps = 28;
        var center = new Vector2(_smoke.Width * 0.5f);
        for (int i = wisps - 1; i >= 0; i--)
        {
            double time = _mistElapsed / (3.7 + i % 5 * 0.22) + i * 0.381966;
            float age = (float)(time - Math.Floor(time));
            float fall = MathHelper.SmoothStep(0, 1, Math.Min(1, age / 0.46f));
            float spread = MathHelper.SmoothStep(0, 1, MathHelper.Clamp((age - 0.28f) / 0.72f, 0, 1));
            float tide = (float)Math.Sin(_mistElapsed * 1.4 + i * 0.9);
            float direction = i % 2 == 0 ? -1 : 1;
            float drift = wind * age * age * (46 + tide * 9);
            float fan = 22 + i % 7 * 3.7f;
            var point = new Vector2(well.X + direction * (3 + spread * fan) + drift + tide * (2 + 4 * spread),
                MathHelper.Lerp(well.Y, well.GroundY, fall) + spread * (3 + i % 6 * 1.8f));
            float birth = MathHelper.Clamp(age * 11, 0, 1);
            float fade = 1 - MathHelper.SmoothStep(0, 1, MathHelper.Clamp((age - 0.39f) / 0.61f, 0, 1));
            float opacity = birth * fade;
            bool purple = i % 4 < 2;
            Color color = glow == 0
                ? (purple ? new Color(147, 94, 169) : new Color(100, 158, 111)) * (opacity * 0.62f)
                : new Color(purple ? 0.74f : 0.33f, purple ? 0.31f : 0.92f,
                    purple ? 1f : 0.46f, opacity * glow * 0.56f);
            float width = (13 + spread * 39) * (1 + wind * 0.38f);
            float height = MathHelper.Lerp(14, 16, spread) * (1 - wind * 0.12f);
            if (glow > 0)
            {
                width *= 1.46f;
                height *= 1.52f;
            }

            sprites.Draw(_smoke, origin + point * scale, null, color, 0, center,
                scale * new Vector2(width, height) / _smoke.Width, SpriteEffects.None, 0);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _clip.Dispose();
        _alcove?.Dispose();
        _bell?.Dispose();
        _smoke.Dispose();
    }
}
