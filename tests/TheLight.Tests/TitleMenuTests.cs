// 261205_code
// 261205_documentation

using TheLight.Data;
using Xunit;

namespace TheLight.Tests;

/// <summary>Tests the buttons of the title screen, which are read from AppData.</summary>
public class TitleMenuTests
{
    /// <summary>The title screen has the Play button and four menu buttons; only Collection does something yet.</summary>
    [Fact]
    public void TitleScreenHasFiveButtonsAndOnlyPlayAndCollectionDoAnything()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        TitleSettings title = data.Load<TitleSettings>("Game/TitleScreen/TitleScreen.json");

        MenuButtonsSettings menu = Assert.IsType<MenuButtonsSettings>(title.MenuButtons);
        Assert.Equal(["Deckbuilder", "Collection", "Settings", "Quit"], menu.Buttons.Select(button => button.Text));
        Assert.Equal([TitleAction.None, TitleAction.Collection, TitleAction.None, TitleAction.None],
            menu.Buttons.Select(button => button.Action));
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "AppData", menu.Font)));
        Assert.InRange(menu.MaxRowWidthFraction, 0.5f, 1f);
    }
}
