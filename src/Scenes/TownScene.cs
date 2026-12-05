// 261205_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheLight.Data;

namespace TheLight.Scenes;

/// <summary>Shows the starting town with its artwork fitted to the current window.</summary>
internal sealed class TownScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly Texture2D _art;
    private readonly SpriteBatch _sprites;

    /// <summary>Loads the town artwork from AppData.</summary>
    /// <param name="device">The graphics device used to draw the town.</param>
    /// <param name="data">The loader that owns the town texture.</param>
    public TownScene(GraphicsDevice device, GameData data)
    {
        _device = device;
        _art = data.LoadTexture(device, "Game/Town/Town.png");
        _sprites = new SpriteBatch(device);
    }

    /// <inheritdoc/>
    public bool ResizableWindow => true;

    /// <inheritdoc/>
    public bool FreeWindow => true;

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input) => this;

    /// <inheritdoc/>
    public void Draw()
    {
        Viewport view = _device.Viewport;
        if (view.Width <= 0 || view.Height <= 0)
            return;

        Point size = WindowShape.LargestFit(view.Width, view.Height, (double)_art.Width / _art.Height);
        var destination = new Rectangle((view.Width - size.X) / 2, (view.Height - size.Y) / 2, size.X, size.Y);

        _device.Clear(Color.Black);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        _sprites.Draw(_art, destination, Color.White);
        _sprites.End();
    }

    /// <inheritdoc/>
    public void Dispose() => _sprites.Dispose();
}
