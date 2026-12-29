// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Shows every effect of the library on every backdrop that it has. Each art style is a class of its own, so that they run at the same time.</summary>
public abstract class EveryBackdropTests(ArtStyleName style) : IDisposable
{
    private readonly HeadlessGame<EffectsEditor> editor = HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1600, 900));

    public static TheoryData<string> Names =>
        [.. HeadlessGame.Start(start => new EffectsEditor(start)).Game.Library.Effects.Select(effect => effect.Name)];

    private EffectPage Page => editor.Game.EffectPage;

    public void Dispose()
    {
        editor.Dispose();
        GC.SuppressFinalize(this);
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryEffectIsShownOnEveryBackdrop(string name)
    {
        ShelfEffect effect = editor.Game.Library.Find(name)!;
        int backdrops = EffectStage.FindBackdrops(effect.File).Count;
        editor.Play("wait 2 steps");
        editor.Game.Open(effect);
        editor.Play("wait 2 steps");
        Choose("Style", (int)style);
        HashSet<BackdropKind> seen = [];

        for (int backdrop = 0; backdrop < backdrops; backdrop++)
        {
            Choose("Backdrop", backdrop);
            editor.Play("wait 5 steps");
            seen.Add(Page.Stage.Backdrop);
        }

        Assert.Equal(style, Page.Style);
        Assert.Equal(backdrops, seen.Count);
        Assert.False(Page.Document!.History.HasUnsavedChanges);
    }

    private void Choose(string name, int index)
    {
        Assert.True(editor.Game.Screen.GiveKeyboardTo(name));
        editor.Play("press key enter\npress key home\n" + string.Concat(Enumerable.Repeat("press key down\n", index)) + "press key enter\nwait 1 step");
    }
}

/// <summary>Every backdrop in the realistic style.</summary>
public sealed class EveryRealisticBackdropTests() : EveryBackdropTests(ArtStyleName.Realistic);

/// <summary>Every backdrop in the cartoon style.</summary>
public sealed class EveryCartoonBackdropTests() : EveryBackdropTests(ArtStyleName.Cartoon);

/// <summary>Every backdrop in pixel art.</summary>
public sealed class EveryPixelArtBackdropTests() : EveryBackdropTests(ArtStyleName.PixelArt);
