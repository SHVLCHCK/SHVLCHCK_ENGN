// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Engine;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The manual that the editor shows inside itself.</summary>
public sealed class ManualInEditorTests : IDisposable
{
    private readonly HeadlessGame<EffectsEditor> editor = HeadlessGame.Start(start => new EffectsEditor(start));

    public ManualInEditorTests()
    {
        editor.Play("wait 1 step");
    }

    public void Dispose()
    {
        editor.Dispose();
    }

    [Fact]
    public void ItOpensAtThePageAboutWhatIsOnTheScreen()
    {
        Assert.Equal("The library", OpenManual());

        editor.Game.Open(editor.Game.Library.Effects.First(effect => effect.File.Parts is not null));
        editor.Play("wait 1 step");
        Assert.Equal("The page of an effect", OpenManual());
        editor.Game.EffectPage.Controls.GoTo(EditingWay.Parts);
        Assert.Equal("Parts", OpenManual());
        editor.Game.EffectPage.Controls.GoTo(EditingWay.Variations);
        Assert.Equal("Variations", OpenManual());

        Assert.True(editor.Game.Screen.GiveKeyboardTo("pages"));
        editor.Play("press key right");
        Assert.Equal("Scenes and the tour", OpenManual());
        editor.Game.Screen.GiveKeyboardTo("pages");
        editor.Play("press key right");
        Assert.Equal("Keys and mouse", OpenManual());
    }

    /// <summary>Whoever only looks something up finds the work as it was.</summary>
    [Fact]
    public void ThePageBelowIsAsBefore()
    {
        editor.Game.Open(editor.Game.Library.Effects[0]);
        editor.Play("wait 5 steps\npress manual\npress key pageDown\npress key right\npress manual\nwait 1 step");

        Assert.False(editor.Game.IsManualOpen);
        Assert.Equal(EditorPage.Effect, editor.Game.Page);
        Assert.Same(editor.Game.Library.Effects[0].File, editor.Game.EffectPage.Document!.Effect.File);
    }

    /// <summary>No page may have something that the panel cannot show, and no picture may be missing.</summary>
    [Fact]
    public void EveryPageCanBeShown()
    {
        editor.Play("press manual\npress key escape\npress manual");
        editor.Game.ManualPanel.Open();
        editor.Play("wait 1 step\npress key right");
        int count = 0;
        string? before;

        do
        {
            before = editor.Game.ManualPanel.PageTitle;
            editor.Play("press key right");
            count++;
        }
        while (editor.Game.ManualPanel.PageTitle != before);

        Assert.True(count > 100, $"Only {count} pages were shown.");
        Assert.Empty(editor.OpenedWebPages);
    }

    private string? OpenManual()
    {
        editor.Play("press manual\nwait 1 step");
        Assert.True(editor.Game.IsManualOpen);
        string? title = editor.Game.ManualPanel.PageTitle;
        editor.Play("press key escape\nwait 1 step");
        Assert.False(editor.Game.IsManualOpen);
        return title;
    }
}
