// 261229_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Two figures opposite each other, a shield that somebody can click on, and the pictures of the patterns.</summary>
public sealed class DuelTests : IDisposable
{
    private const string Magic = "effects/magic-and-energy/";
    private const float StepSeconds = 1f / 60f;

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1280, 720));

    private readonly EditorHand hand;

    public DuelTests()
    {
        hand = new EditorHand(editor);
        editor.Play("wait 2 steps");
    }

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [InlineData("steady-beam", true, false)]
    [InlineData("chain-lightning", true, false)]
    [InlineData("magic-missile", true, false)]
    [InlineData("shield-bubble", true, true)]
    [InlineData("shield-wall", true, true)]
    [InlineData("simple-circle", false, false)]
    public void WhatGoesFromOneToAnotherIsShownWithTwoFigures(string name, bool isDuel, bool canBeHit)
    {
        Open(name);

        Assert.Equal((isDuel, canBeHit), (Stage.IsDuel, Stage.CanBeHit));
        Assert.Equal(!isDuel, Stage.CanMove);
    }

    [Theory]
    [InlineData("shield-bubble")]
    [InlineData("shield-honeycomb")]
    [InlineData("shield-wall")]
    [InlineData("breaking-shield")]
    public void AClickOnTheShieldHitsItAndAClickBesideItDoesNot(string name)
    {
        Open(name);
        ScreenArea view = editor.Game.EffectPage.ViewArea;
        ScreenSize size = new((int)view.Width, (int)view.Height);
        StepUntilItIsThere();
        List<Vector2> hits = [];

        for (float x = 5f; x < size.Width; x += 20f)
        {
            for (float y = 5f; y < size.Height; y += 20f)
            {
                Vector2 spot = new(x, y);

                if (Stage.HitAt(spot, size))
                {
                    hits.Add(spot);
                }
            }
        }

        Assert.NotEmpty(hits);
        Assert.False(Stage.HitAt(new Vector2(2f, 2f), size));
        Assert.All(hits, spot => Assert.InRange(spot.X, 5f, size.Width * 0.75f));
        int before = Stage.ThingCount;
        Stage.HitAt(hits[hits.Count / 2], size);
        Stage.Step(speed: 1f);
        Assert.True(Stage.ThingCount > before);
    }

    [Fact]
    public void AClickInTheViewReachesTheShield()
    {
        Open("shield-bubble");
        string before = hand.Document.History.Current;
        ScreenArea view = editor.Game.EffectPage.ViewArea;
        ScreenSize size = new((int)view.Width, (int)view.Height);
        StepUntilItIsThere();
        Vector2 spot = FindShield(size);
        editor.Play("wait 30 steps");
        int without = Stage.ThingCount;

        hand.ClickAt(new Vector2(view.Left, view.Top) + spot);

        Assert.True(Stage.ThingCount > without, $"{Stage.ThingCount} and {without}");
        Assert.Same(before, hand.Document.History.Current);
    }

    [Theory]
    [InlineData("steady-beam")]
    [InlineData("chain-lightning")]
    [InlineData("magic-missile")]
    [InlineData("healing-light")]
    [InlineData("shield-honeycomb")]
    [InlineData("breaking-shield")]
    [InlineData("frozen")]
    [InlineData("black-hole")]
    public void ThePictureOfACardShowsAGoodMoment(string name)
    {
        Open(name);

        Stage.GoToStill();

        Assert.InRange(Stage.Seconds, 0.1f, 5.1f);
    }

    [Theory]
    [InlineData("forked-bolt", 0.4f, 0.6f)]
    [InlineData("frozen", 1.6f, 1.8f)]
    [InlineData("meteor", 1.1f, 1.3f)]
    [InlineData("rain-of-arrows", 0.85f, 1.1f)]
    public void ThePictureOfACardShowsWhatTheEffectIs(string name, float from, float to)
    {
        Open(name);

        // The bolt is still there, all of the ice has grown, and what falls has landed.
        Stage.GoToStill();

        Assert.InRange(Stage.Seconds, from, to);
    }

    [Fact]
    public void ALineFindsTheNearSideOfABall()
    {
        Vector3 center = new(1f, 2f, 0f);

        Vector3? found = DuelScene.FindOnBall(new Vector3(1f, 2f, 10f), -Vector3.UnitZ, center, radius: 2f);

        Assert.Equal(new Vector3(1f, 2f, 2f), found);
        Assert.Null(DuelScene.FindOnBall(new Vector3(3.1f, 2f, 10f), -Vector3.UnitZ, center, radius: 2f));
    }

    [Fact]
    public void APatternIsChosenFromItsPicture()
    {
        Open("shield-honeycomb");
        hand.GoTo(EditingWay.Parts);
        ShapePart part = FindPainted();
        hand.Document.ChosenPart = part.Id;
        editor.Play("wait 2 steps");
        string before = hand.Document.History.Current;
        string place = $"{part.Id}.pattern";
        Assert.False(hand.CanFind($"{place} Runes"));

        hand.Click(ValueNames.Describe("pattern"));
        Assert.All(Enum.GetValues<EffectPattern>(), pattern => Assert.True(hand.CanFind($"{place} {ValueNames.MakeReadable(pattern.ToString())}"), $"{pattern} is missing."));
        Assert.Same(before, hand.Document.History.Current);
        hand.Click($"{place} Runes");

        Assert.Equal(EffectPattern.Runes, FindPainted().Pattern);
        hand.Play("press key z with control\nwait 2 steps");
        Assert.Equal(before, hand.Document.History.Current);

        ShapePart FindPainted()
        {
            return hand.File.Parts!.OfType<ShapePart>().First(shape => shape is { Form: ShapeForm.Painted, OnBall: true });
        }
    }

    [Fact]
    public void EveryPatternHasItsOwnPlaceOnTheSheet()
    {
        using HeadlessGame<PicturesGame> game = HeadlessGame.Start(_ => new PicturesGame(), data: GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data")));
        PatternPictures pictures = game.Game.Pictures!;

        Sprite[] sprites = [.. Enum.GetValues<EffectPattern>().Select(pictures.CreateSprite)];
        pictures.Draw();

        Assert.Equal(sprites.Length, sprites.Select(sprite => sprite.Region).Distinct().Count());
        Assert.All(sprites, sprite => Assert.InRange(sprite.Region!.Value.Y + sprite.Region.Value.Height, 1, sprite.Sheet.Texture.Height));
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find($"{Magic}{name}.json")!);
        editor.Play("wait 3 steps");
    }

    /// <summary>The first figure waits a moment, and a shield grows for a moment.</summary>
    private void StepUntilItIsThere()
    {
        for (int step = 0; step < 0.6f / StepSeconds; step++)
        {
            Stage.Step(speed: 1f);
        }
    }

    private Vector2 FindShield(ScreenSize size)
    {
        for (float x = 5f; x < size.Width; x += 10f)
        {
            Vector2 spot = new(x, size.Height * 0.55f);

            if (Stage.HitAt(spot, size))
            {
                return spot + new Vector2(25f, 0f);
            }
        }

        throw new InvalidOperationException("The shield is not found.");
    }

    /// <summary>A game that has only the pictures, because a program gets its graphics when it loads.</summary>
    private sealed class PicturesGame : Game
    {
        public PatternPictures? Pictures { get; private set; }

        protected override void Load(GameDevices devices)
        {
            Pictures = new PatternPictures(devices.Graphics);
        }

        protected override void Update(StepTime time, InputState input)
        {
        }

        protected override void Draw(Frame frame)
        {
        }
    }
}
