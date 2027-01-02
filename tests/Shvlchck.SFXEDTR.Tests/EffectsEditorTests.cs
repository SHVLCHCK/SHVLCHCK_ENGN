// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Engine;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Uses the whole editor without a window, the way a person would.</summary>
public sealed class EffectsEditorTests : IDisposable
{
    private readonly HeadlessGame<EffectsEditor> editor = HeadlessGame.Start(start => new EffectsEditor(start));

    public void Dispose()
    {
        editor.Dispose();
    }

    [Fact]
    public void ItStartsWithTheLibrary()
    {
        editor.Play("wait 1 step");

        Assert.Equal(EditorPage.Library, editor.Game.Page);
        string state = editor.GetState().ToJson();
        Assert.Contains("\"search\"", state);
        Assert.Contains("\"library border\"", state);
        Assert.Contains("\"Lamps and glow\"", state);
    }

    [Fact]
    public void ItAsksBeforeItClosesOnlyWhenSomethingChanged()
    {
        editor.Play("wait 1 step");
        Assert.False(editor.Game.Screen.HasPopup);
        editor.Game.Open(editor.Game.Library.Find("effects/light-and-moods/torch.json")!);
        editor.Game.EffectPage.Controls.GoTo(EditingWay.Parts);
        editor.Play("wait 2 steps");
        GiveKeyboardTo("Copy part");
        editor.Play("press key enter\nwait 2 steps");
        Assert.True(editor.Game.EffectPage.HasUnsavedChanges);

        editor.Play("ask to close\nwait 2 steps");
        Assert.True(editor.Game.Screen.HasPopup);

        editor.Play("press key escape\nwait 1 step");
        Assert.False(editor.IsClosed);
        Assert.False(editor.Game.Screen.HasPopup);

        editor.Play("ask to close\nwait 2 steps\npress key enter\nwait 1 step");
        Assert.True(editor.IsClosed);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(200, 100)]
    [InlineData(5000, 3000)]
    public void AnyWindowSizeWorks(int width, int height)
    {
        using HeadlessGame<EffectsEditor> resized = HeadlessGame.Start(
            start => new EffectsEditor(start), screenSize: new ScreenSize(width, height) { DisplayScale = 2f });

        resized.Play(
            "press key tab\npress key tab\npress key tab\npress key tab\npress key right\npress key right\npress key right\nwait 1 step\npress key tab\npress key enter\nwait 5 steps");

        Assert.Equal(EditorPage.Scenes, resized.Game.Page);
        resized.Game.Open(resized.Game.Library.Find("effects/light-and-moods/torch.json")!);
        resized.Play("wait 20 steps");
        Assert.Equal(EditorPage.Effect, resized.Game.Page);
    }

    private void GiveKeyboardTo(string name)
    {
        Assert.True(editor.Game.Screen.GiveKeyboardTo(name), $"There is no control named '{name}'.");
    }
}
