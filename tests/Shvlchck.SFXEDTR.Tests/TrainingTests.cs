// 261229_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The figure that swings a weapon at a post, and what somebody can choose for it.</summary>
public sealed class TrainingTests : IDisposable
{
    private const string Axe = "effects/hits/heavy-axe.json";
    private const int StepsPerRound = 200;

    private readonly HeadlessGame<EffectsEditor> editor;
    private readonly EditorHand hand;

    public TrainingTests()
    {
        editor = HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1600, 900));
        hand = new EditorHand(editor);
        editor.Play("wait 2 steps");
    }

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    public void Dispose()
    {
        editor.Dispose();
    }

    /// <summary>The pictures of the figure and the numbers for them are made by different programs.</summary>
    [Fact]
    public void EveryWeaponReachesThePostWhenItHits()
    {
        TrainingGround ground = Stage.Training;
        Assert.Equal(Enum.GetValues<EffectWeapon>(), ground.Entry.Weapons.Select(weapon => weapon.Weapon));

        foreach (WeaponEntry weapon in ground.Entry.Weapons)
        {
            IReadOnlyList<IReadOnlyList<float>> places = ground.Places[weapon.Motion];
            Assert.Equal(ground.Fighter[weapon.Motion].FrameCount, places.Count);
            Assert.All(weapon.HitsAt, moment => Assert.InRange(moment, weapon.BeginsAt, weapon.EndsAt));
            Assert.InRange(weapon.EndsAt, weapon.BeginsAt, places.Count - 1);

            if (weapon.Shot is null)
            {
                const float Near = 0.45f;
                Assert.All(weapon.HitsAt, moment => Assert.InRange(places[moment][2], weapon.Reach - Near, weapon.Reach + Near));
            }
        }
    }

    [Theory]
    [InlineData("sword")]
    [InlineData("heavy-axe")]
    [InlineData("double-cut")]
    [InlineData("claws")]
    [InlineData("whip")]
    [InlineData("pistol-shot")]
    [InlineData("shotgun-shot")]
    [InlineData("cannon-shot")]
    public void WhatFliesOffDependsOnThePost(string name)
    {
        Open($"effects/hits/{name}.json");
        Assert.True(Stage.CanChooseMaterial);
        HashSet<string> rounds = [];

        for (int material = 0; material < 5; material++)
        {
            Stage.PostMaterial = material;
            rounds.Add(string.Join(' ', PlayRound()));
        }

        Assert.Equal(5, rounds.Count);
    }

    [Fact]
    public void AnEffectForOneMaterialHasItsOwnPost()
    {
        Open("effects/hits/water-splash.json");

        Assert.False(Stage.CanChooseMaterial);
        Assert.Equal("Water", Stage.Training.Entry.Materials[Stage.PostMaterial].Name);
    }

    /// <summary>The first of the two cuts holds the figure, so the second one comes later.</summary>
    [Fact]
    public void AFreezeHoldsTheFigureOnlyWhenItIsWanted()
    {
        Open("effects/hits/double-cut.json");
        int[] withFreeze = FindHits();
        Stage.HasFeel = false;
        int[] without = FindHits();

        Assert.Equal((2, 2), (withFreeze.Length, without.Length));
        Assert.Equal(without[0], withFreeze[0]);
        Assert.InRange(withFreeze[1] - without[1], 2, 10);
    }

    [Fact]
    public void TheChoicesOfTheViewChangeOnlyTheView()
    {
        Open(Axe);
        string before = hand.Document.History.Current;

        hand.Choose("Post of", 2);
        hand.Click("Freeze, shake");

        Assert.Equal(2, Stage.PostMaterial);
        Assert.False(Stage.HasFeel);
        Assert.Same(before, hand.Document.History.Current);
    }

    [Fact]
    public void AllChoicesBelowTheViewFitIntoTheWindow()
    {
        const float HalfCheckBox = 30f;
        const int HeightAsItOpens = 720;
        using HeadlessGame<EffectsEditor> small = HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1280, HeightAsItOpens));
        EditorHand smallHand = new(small);
        small.Game.Open(small.Game.Library.Find(Axe)!);
        smallHand.Play("wait 3 steps");
        ScreenArea view = small.Game.EffectPage.ViewArea;

        foreach (string name in (string[])["Each time new", "Freeze, shake", "Calm", "Sound", "Repeat", "Post of"])
        {
            Vector2 place = smallHand.Find(name);

            Assert.InRange(place.X, view.Left + HalfCheckBox, view.Left + view.Width - HalfCheckBox);
            Assert.InRange(place.Y, view.Top + view.Height, HeightAsItOpens - 12f);
        }
    }

    [Fact]
    public void AnEffectSaysWithWhichWeaponItIsShown()
    {
        Open("effects/hits/sword.json");
        string before = hand.Document.History.Current;
        hand.Click("Set up this page");

        hand.Choose("Shown with", (int)EffectWeapon.Axe);

        Assert.Equal(EffectWeapon.Axe, hand.File.Weapon);
        hand.Choose("Shown with", (int)EffectWeapon.Sword);
        Assert.Null(hand.File.Weapon);
        Assert.Equal(before, hand.Document.History.Current);
    }

    [Fact]
    public void AWordIsTypedInItsField()
    {
        Open("effects/hits/miss.json");
        hand.GoTo(EditingWay.Parts);
        hand.Document.ChosenPart = hand.File.Parts!.OfType<WordPart>().First().Id;
        hand.Play("wait 2 steps");

        hand.Type(ValueNames.Describe("text"), "Dodged");

        Assert.Equal("Dodged", hand.File.Parts!.OfType<WordPart>().First().Text);
    }

    [Theory]
    [InlineData("sword")]
    [InlineData("cannon-shot")]
    [InlineData("flying-shell")]
    [InlineData("metal-hit")]
    [InlineData("damage")]
    [InlineData("outline-through-walls")]
    public void ThePictureOfACardShowsAGoodMoment(string name)
    {
        Open($"effects/hits/{name}.json");

        Stage.GoToStill();

        Assert.InRange(Stage.Seconds, 0.1f, 3f);
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find(name)!);
        editor.Play("wait 2 steps");
    }

    private int[] PlayRound()
    {
        Stage.Restart();
        int[] counts = new int[StepsPerRound];

        for (int step = 0; step < StepsPerRound; step++)
        {
            Stage.Step(speed: 1f);
            counts[step] = Stage.ThingCount;
        }

        return counts;
    }

    /// <summary>Gives the steps in which the effects ask for a freeze.</summary>
    private int[] FindHits()
    {
        Stage.Restart();
        List<int> hits = [];

        for (int step = 0; step < StepsPerRound / 2; step++)
        {
            Stage.Step(speed: 1f);

            if (Stage.Wishes.ToArray().Any(wish => wish.Kind == EffectWishKind.Freeze))
            {
                hits.Add(step);
            }
        }

        return [.. hits];
    }
}
