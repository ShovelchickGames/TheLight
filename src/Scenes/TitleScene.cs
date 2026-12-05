// 261205_code
// 261205_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using TheLight.Data;

namespace TheLight.Scenes;

/// <summary>
/// The game title, its lines of words, each centred above the next, with a sound as it appears. The Play button and the
/// menu buttons beside it in one row (Deckbuilder and Collection, then placeholders for Settings and Quit) follow after a pause, or at once
/// on a click.
/// </summary>
internal sealed class TitleScene : IScene
{
    private readonly GraphicsDevice _device;
    private readonly Func<IScene> _next;
    private readonly Func<IScene>? _collection;
    private readonly UiFont? _menuFont;
    private readonly TitleSettings _settings;
    private readonly SpriteBatch _sprites;
    // The words are trimmed to their letters and drawn at their relative sizes
    // (see Game/TitleScreen/TitleScreenArt.json), with a separate scale for the header.
    private readonly Texture2D[] _words;
    private readonly Texture2D _playButton;
    private readonly SoundEffect? _appearanceSound;
    private readonly Texture2D _pixelTexture;
    private bool _hasDrawnTitle;
    private TimeSpan _time;

    /// <summary>Loads the title screen.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="next">Makes the screen that Play leads to.</param>
    /// <param name="collection">Makes the Collection screen, which the Collection button leads to; without it that button does nothing.</param>
    /// <param name="returning">True when coming back from another screen: the buttons are there at once and the sound does not play again.</param>
    public TitleScene(GraphicsDevice device, GameData data, Func<IScene> next, Func<IScene>? collection = null,
        bool returning = false)
    {
        _device = device;
        _next = next;
        _collection = collection;
        _settings = data.Load<TitleSettings>("Game/TitleScreen/TitleScreen.json");
        _sprites = new SpriteBatch(device);
        _pixelTexture = new Texture2D(device, 1, 1);
        _pixelTexture.SetData([Color.White]);
        _words = [.. _settings.WordImages.Select(image => data.LoadTexture(device, image))];
        _playButton = data.LoadTexture(device, _settings.PlayButton.Image);
        if (_settings.AppearanceSound is { } sound)
            _appearanceSound = data.LoadSound(sound);
        if (_settings.MenuButtons is { } menu)
            _menuFont = new UiFont(device, data, menu.Font);
        if (returning)
        {
            _time = TimeSpan.FromSeconds(_settings.PlayButton.DelaySeconds);
            _hasDrawnTitle = true;
        }
    }

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        _time += elapsed;
        if (input.Clicked)
        {
            // An early click only brings up the button; it takes another to press it.
            if (!ButtonShown)
                _time = TimeSpan.FromSeconds(_settings.PlayButton.DelaySeconds);
            else if (Arrange().Button.Contains(input.Pointer))
                return _next();
            else if (MenuAreas().FirstOrDefault(entry => entry.Area.Contains(input.Pointer)) is { Button: { } pressed }
                && pressed.Action == TitleAction.Collection && _collection is not null)
                return _collection();
        }

        return this;
    }

    /// <summary>True once the Play button has appeared.</summary>
    private bool ButtonShown => _time >= TimeSpan.FromSeconds(_settings.PlayButton.DelaySeconds);

    // Where the title and the button go in the current window.
    /// <summary>Works out where the title and the button go in the current window.</summary>
    /// <returns>The title's scale, top and word gap, and the button's area.</returns>
    private (float HeaderScale, float HeaderTop, float HeaderGap, float TitleScale, float TitleTop,
        float TitleGap, Rectangle Button) Arrange()
    {
        Viewport view = _device.Viewport;
        int headerCount = Math.Clamp(_settings.HeaderWordCount, 0, _words.Length);
        Texture2D[] header = _words[..headerCount];
        Texture2D[] title = _words[headerCount..];
        float headerScale = 1, headerTop = 0, headerGap = 0, titleScale = 1, titleTop = 0, titleGap = 0;
        if (header.Length > 0)
        {
            headerGap = (float)header.Average(word => word.Height) * _settings.WordGapFraction;
            float headerHeight = header.Sum(word => word.Height) + headerGap * (header.Length - 1);
            headerScale = Math.Min(view.Width * _settings.HeaderWidthFraction / header.Max(word => word.Width),
                view.Height * _settings.HeaderMaxHeightFraction / headerHeight);
            headerTop = view.Height * _settings.HeaderTopFraction;
        }

        if (title.Length > 0)
        {
            titleGap = (float)title.Average(word => word.Height) * _settings.WordGapFraction;
            float titleHeight = title.Sum(word => word.Height) + titleGap * (title.Length - 1);
            float titleAreaTop = 0;
            if (header.Length > 0)
            {
                titleAreaTop = headerTop + header.Sum(word => word.Height) * headerScale
                    + headerGap * (header.Length - 1) * headerScale
                    + view.Height * _settings.HeaderTitleGapFraction;
            }
            float titleAreaHeight = Math.Max(0, view.Height - titleAreaTop);
            titleScale = Math.Min(view.Width * _settings.WidestWordWidthFraction / title.Max(word => word.Width),
                titleAreaHeight * _settings.MaxHeightFraction / titleHeight);
            // Centred in the window, but never up into the header.
            titleTop = Math.Max(titleAreaTop, (view.Height - titleHeight * titleScale) / 2);
        }

        PlayButtonSettings button = _settings.PlayButton;
        float titleBottom = titleTop + (title.Sum(word => word.Height) + titleGap * Math.Max(0, title.Length - 1)) * titleScale;
        float space = view.Height - titleBottom;
        float height = Math.Min(view.Height * button.HeightFraction, space * button.MaxSpaceFraction);
        float width = height * _playButton.Width / _playButton.Height;
        float rowWidth = width;
        if (_settings.MenuButtons is { } menu && _menuFont is not null)
        {
            // Play and the menu buttons share one row, centred, and shrink together to fit the window's width.
            rowWidth += MenuWidths((int)height).Sum() + menu.Buttons.Length * menu.GapFraction * height;
            float scale = Math.Min(1, view.Width * menu.MaxRowWidthFraction / rowWidth);
            height *= scale;
            width *= scale;
            rowWidth *= scale;
        }

        var bounds = new Rectangle((int)((view.Width - rowWidth) / 2), (int)(titleBottom + (space - height) / 2),
            (int)width, (int)height);
        return (headerScale, headerTop, headerGap, titleScale, titleTop, titleGap, bounds);
    }

    /// <summary>Works out the widths of the menu buttons for a Play button of the given height.</summary>
    /// <param name="playHeight">The Play button's height in pixels.</param>
    /// <returns>Each menu button's width, from the left; empty if the screen has no menu buttons.</returns>
    private float[] MenuWidths(int playHeight)
    {
        if (_settings.MenuButtons is not { } menu || _menuFont is null)
            return [];

        float height = playHeight * menu.HeightFraction;
        return [.. menu.Buttons.Select(button => _menuFont.Width(button.Text, height * 0.55f) + height)];
    }

    /// <summary>Where the menu buttons go: in the Play button's row, to its right.</summary>
    /// <returns>Each button and its area, from the left; empty if the screen has no menu buttons.</returns>
    private IEnumerable<(MenuButton Button, Rectangle Area)> MenuAreas()
    {
        if (_settings.MenuButtons is not { } menu || _menuFont is null)
            yield break;

        Rectangle play = Arrange().Button;
        int height = (int)(play.Height * menu.HeightFraction);
        int gap = (int)(play.Height * menu.GapFraction);
        float[] widths = MenuWidths(play.Height);
        int left = play.Right;
        for (int index = 0; index < widths.Length; index++)
        {
            left += gap;
            yield return (menu.Buttons[index],
                new Rectangle(left, play.Center.Y - height / 2, (int)widths[index], height));
            left += (int)widths[index];
        }
    }

    /// <inheritdoc/>
    public void Draw()
    {
        Viewport view = _device.Viewport;
        (float headerScale, float headerTop, float headerGap, float titleScale, float titleTop,
            float titleGap, Rectangle button) = Arrange();

        _device.Clear(_settings.BackgroundColor);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        DrawLines(_words[..Math.Clamp(_settings.HeaderWordCount, 0, _words.Length)], headerTop, headerGap, headerScale);
        DrawLines(_words[Math.Clamp(_settings.HeaderWordCount, 0, _words.Length)..], titleTop, titleGap, titleScale);

        if (ButtonShown)
        {
            DrawCentred(_playButton, button.Y, (float)button.Height / _playButton.Height);
            if (_settings.MenuButtons is { } menu && _menuFont is not null)
            {
                _menuFont.SetTransform(Matrix.Identity);
                foreach ((MenuButton menuButton, Rectangle area) in MenuAreas())
                {
                    _sprites.Draw(_pixelTexture, area, menu.Fill);
                    _menuFont.DrawMiddle(_sprites, menuButton.Text, area.Center.ToVector2(), area.Height * 0.55f,
                        menu.TextColor, area.Width * 0.9f);
                }
            }
        }

        _sprites.End();

        if (!_hasDrawnTitle)
        {
            _hasDrawnTitle = true;
            _appearanceSound?.Play();
        }

        void DrawLines(Texture2D[] lines, float top, float gap, float imageScale)
        {
            float y = top;
            foreach (Texture2D word in lines)
            {
                DrawCentred(word, y, imageScale);
                y += (word.Height + gap) * imageScale;
            }
        }

        void DrawCentred(Texture2D image, float y, float imageScale) => _sprites.Draw(image,
            new Vector2((view.Width - image.Width * imageScale) / 2, y), null, Color.White, 0,
            Vector2.Zero, imageScale, SpriteEffects.None, 0);
    }

    // The textures and sound belong to GameData.
    /// <inheritdoc/>
    public void Dispose()
    {
        _sprites.Dispose();
        _pixelTexture.Dispose();
        _menuFont?.Dispose();
    }
}
