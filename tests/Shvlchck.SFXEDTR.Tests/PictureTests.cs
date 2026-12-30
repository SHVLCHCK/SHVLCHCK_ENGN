// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Looks of the whole picture and ways from one picture to the next, in the editor.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class PictureTests : IDisposable
{
    private const string Folder = "effects/screen-and-scene-changes/";
    private const string Wipe = "wipe";

    private readonly HeadlessGame<EffectsEditor> editor;
    private readonly EditorHand hand;

    public PictureTests()
    {
        editor = HeadlessGame.Start(start => new EffectsEditor(start), canTakeScreenshots: true, screenSize: new ScreenSize(1600, 900));
        hand = new EditorHand(editor);
        editor.Play("wait 2 steps");
    }

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    public void Dispose()
    {
        editor.Dispose();
    }

    [Fact]
    public void AChangeStartsAfterAMomentAndComesToItsEnd()
    {
        Open(Wipe);
        Assert.True(Stage.IsChange);
        Assert.Equal(0f, Stage.ChangeShare);

        List<float> shares = [];

        for (int step = 0; step < 100; step++)
        {
            Stage.Step(1f);
            shares.Add(Stage.ChangeShare);
        }

        Assert.Equal(shares.Order(), shares);
        Assert.Equal(1f, shares[^1]);
        Assert.Contains(shares, share => share is > 0.4f and < 0.6f);
    }

    [Fact]
    public void AChangePlaysItsSoundOnceWhenItStarts()
    {
        Open(Wipe);
        Stage.Restart();
        List<string> sounds = [];

        for (int step = 0; step < 100; step++)
        {
            Stage.Step(1f);

            if (Stage.NewSound is string sound)
            {
                sounds.Add(sound);
            }
        }

        Assert.Equal(["sounds/change-soft.wav"], sounds);
    }

    /// <summary>Drags the slider, which holds the change where it is.</summary>
    [Fact]
    public void AChangeCanBeStoppedHalfway()
    {
        Open(Wipe);
        hand.Choose("Backdrop", 1); // In the garden, somebody breathes, also while the effect stands still.
        hand.Click("How far");
        float halfway = Stage.ChangeShare;
        hand.Play("move mouse to 5 5\nwait 60 steps");
        IReadOnlyList<Color> first = ReadView();

        hand.Play("wait 60 steps");

        Assert.InRange(halfway, 0.3f, 0.7f);
        Assert.Equal(halfway, Stage.ChangeShare);
        Assert.Equal(first, ReadView());

        hand.Click("Pause");
        hand.Play("wait 40 steps");
        Assert.NotEqual(halfway, Stage.ChangeShare);
    }

    [Fact]
    public void AChangeCanStartFromAMenu()
    {
        Open(Wipe);
        hand.Choose("From", 0);
        Assert.Null(Stage.ChangesFrom);

        hand.Choose("From", 2);
        Assert.NotNull(Stage.ChangesFrom);
    }

    [Fact]
    public void TheSoundOfAChangeCanBeChosenAndTakenAway()
    {
        Open(Wipe);
        hand.GoTo(EditingWay.Parts);
        hand.Choose("Sound", 0);
        Assert.Null(hand.File.Change!.Sound);

        hand.Choose("Sound", 1);
        Assert.Contains(hand.File.Change!.Sound, hand.SoundNames);
    }

    [Fact]
    public void ALookOfThePictureCanCoverTexts()
    {
        Open("old-tv");
        Assert.True(Stage.CanPlay);
        Assert.False(Stage.HasParts);
        Assert.Null(hand.File.Screen!.CoversTexts);

        hand.GoTo(EditingWay.Parts);
        hand.Click("Texts change too");
        Assert.True(hand.File.Screen!.CoversTexts);

        hand.Click("Texts change too");
        Assert.Null(hand.File.Screen!.CoversTexts);
    }

    [Theory]
    [InlineData(Wipe, "How far", "From")]
    [InlineData("bad-signal", "Calm", "Calm")]
    public void AllChoicesBelowTheViewFitIntoTheWindow(string name, string first, string second)
    {
        const float HalfCheckBox = 30f;
        const int HeightAsItOpens = 720;
        using HeadlessGame<EffectsEditor> small = HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1280, HeightAsItOpens));
        EditorHand smallHand = new(small);
        small.Game.Open(small.Game.Library.Find($"{Folder}{name}.json")!);
        smallHand.Play("wait 3 steps");
        ScreenArea view = small.Game.EffectPage.ViewArea;

        foreach (string control in (string[])[first, second, "Repeat"])
        {
            Vector2 place = smallHand.Find(control);

            Assert.InRange(place.X, view.Left + HalfCheckBox, view.Left + view.Width - HalfCheckBox);
            Assert.InRange(place.Y, view.Top + view.Height, HeightAsItOpens - 12f);
        }
    }

    /// <summary>Gives some pixels of the picture that shows the change.</summary>
    private List<Color> ReadView()
    {
        const int Gap = 7;
        Image picture = editor.TakeScreenshot();
        ScreenArea view = editor.Game.EffectPage.ViewArea;
        List<Color> pixels = [];

        for (int y = (int)view.Top + Gap; y < view.Top + view.Height; y += Gap)
        {
            for (int x = (int)view.Left + Gap; x < view.Left + view.Width; x += Gap)
            {
                pixels.Add(picture.GetPixel(x, y));
            }
        }

        return pixels;
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find($"{Folder}{name}.json")!);
        editor.Play("wait 2 steps");
    }
}
