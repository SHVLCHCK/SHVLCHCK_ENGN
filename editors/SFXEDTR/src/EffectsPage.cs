// 261228_code
// 261228_documentation
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The library on the left, an effect in the middle, and its controls on the right. All three are still empty.</summary>
internal sealed class EffectsPage(EditorFile file)
{
    private string searched = "";

    public void Show(ToolScreen screen)
    {
        ShowLibrary(screen);
        ShowControls(screen);
        ShowView(screen);
    }

    private void ShowLibrary(ToolScreen screen)
    {
        screen.BeginArea("library", AreaSide.Left, file.LibraryWidth, file.LeastAreaWidth);
        screen.Heading("Library");
        screen.SearchField("search", ref searched, "Search");
        screen.Note("No effects yet. They come with the next step.");
        screen.EndArea();
    }

    private void ShowControls(ToolScreen screen)
    {
        screen.BeginArea("controls", AreaSide.Right, file.ControlsWidth, file.LeastAreaWidth);
        screen.Heading("Controls");
        screen.Note("Pick an effect in the library, and what can be changed about it appears here.");
        screen.EndArea();
    }

    private static void ShowView(ToolScreen screen)
    {
        // The effect will be drawn below the controls, so nothing may cover it here.
        ScreenArea view = screen.BeginArea("view", AreaSide.Rest, options: AreaOptions.SeeThrough);
        const string Text = "The effect plays here";
        screen.PaintText(Text, view.Center - (screen.MeasureText(Text) / 2f), screen.Style.Colors.FaintText);
        screen.EndArea();
    }
}
