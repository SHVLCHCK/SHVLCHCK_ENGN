// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Moves a noise and a listener through the house with the rooms, and looks at what would be heard.</summary>
public sealed class RoomsSceneTests : IDisposable
{
    private static readonly Vector2 inFirstRoom = new(-3f, 3f);
    private static readonly Vector2 inSecondRoom = new(5f, 3f);
    private static readonly Vector2 inYard = new(4f, -4f);

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1280, 720));

    private readonly EditorHand hand;

    public RoomsSceneTests()
    {
        hand = new EditorHand(editor);
    }

    private EffectPage Page => editor.Game.EffectPage;

    private EffectStage Stage => Page.Stage;

    private RoomsScene Rooms => Stage.Rooms!;

    private IEnumerable<PlayedSound> GoingOn => editor.PlayedSounds.Where(sound => sound.IsLoop && sound.StoppedStep is null);

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [InlineData("cave", BackdropKind.Rooms)]
    [InlineData("old-radio", BackdropKind.Rooms)]
    [InlineData("bee", BackdropKind.Rooms, BackdropKind.Tones)]
    [InlineData("steady-rain", BackdropKind.Tones, BackdropKind.Rooms)]
    internal void EverySoundCanBeHeardInTheRooms(string name, params BackdropKind[] expected)
    {
        Assert.Equal(expected, EffectStage.FindBackdrops(editor.Game.Library.Find($"effects/sounds/{name}.json")!.File));
    }

    [Fact]
    public void ARoomIsHeardWithAnotherSoundThatCanBeChosen()
    {
        Open("cave");
        editor.Play("wait 5 steps");
        Assert.Equal("Step on stone", editor.PlayedSounds[^1].File);
        Assert.Equal(13f, Rooms.First.Settings.Size);

        hand.Choose("Noise", 0);
        editor.Play("wait 30 steps");
        Assert.NotEqual("Step on stone", Rooms.Noise!.Name);
        Assert.False(hand.Document.History.HasUnsavedChanges);
    }

    [Fact]
    public void ASliderChangesTheRoomWhileItIsHeard()
    {
        Open("cave");
        SoundRoom room = Rooms.First;
        string changed = EffectEdits.SetControl(hand.Document.History.Current, 0, 0.5f);
        hand.Document.History.Change("Size", changed);
        editor.Play("wait 2 steps");

        Assert.Same(room, Rooms.First);
        Assert.Equal(6.5f, Rooms.First.Settings.Size);
    }

    [Fact]
    public void TheWayOfASoundGoesThroughTheDoors()
    {
        Open("cave");
        Place(inFirstRoom, inFirstRoom + Vector2.One);
        Assert.Equal(2, Rooms.FindWay().Count);

        Place(inFirstRoom, inSecondRoom);
        Assert.Equal([inFirstRoom, Rooms.InnerDoor, inSecondRoom], Rooms.FindWay());

        Place(inYard, inFirstRoom);
        Assert.Equal([inYard, Rooms.YardDoor, inFirstRoom], Rooms.FindWay());

        Place(inYard, inSecondRoom);
        Assert.Equal([inYard, Rooms.YardDoor, Rooms.InnerDoor, inSecondRoom], Rooms.FindWay());
    }

    /// <summary>The scene draws the way itself, so it has to be the same one that the engine finds.</summary>
    [Fact]
    public void TheEngineHearsTheSoundFromTheSameDoor()
    {
        SoundSpace space = new SoundMixer().Space;
        HearingPlace hearing = new(space);
        Open("cave");
        Place(inYard, inSecondRoom);
        hearing.Listen(Stage);
        SoundPlace place = hearing.FindPlaceOfEffect(Stage, Stage.HeardFile!)!.Value;

        Assert.Same(Rooms.Second, space.ListenerRoom);
        Assert.Null(place.Room);
        Assert.True(space.TryFindRoute(place, out _));
    }

    [Fact]
    public void BothPointsAreDraggedAndStayInThePicture()
    {
        Open("cave");
        ScreenSize view = new(800, 600);
        Assert.True(Stage.HasSecondPoint);
        Stage.MoveBy(StagePoint.Place, new Vector3(1f, 0f, 0f));
        Stage.MoveTo(StagePoint.Second, Stage.FindInView(StagePoint.Place, view)!.Value, view);
        Assert.InRange(Vector2.Distance(Rooms.NoisePlace, Rooms.ListenerPlace), 0f, 0.01f);

        Stage.MoveBy(StagePoint.Second, new Vector3(500f, 0f, 0f));
        Assert.InRange(Stage.FindInView(StagePoint.Second, view)!.Value.X, 0f, view.Width);

        Stage.PutBack(StagePoint.Second);
        Assert.InRange(Rooms.ListenerPlace.X, -2f, 0f);
    }

    [Fact]
    public void WhatMovesByItselfLeavesOnlyTheListenerToDrag()
    {
        Open("passing-car");
        Vector2 before = Rooms.NoisePlace;
        editor.Play("wait 30 steps");

        Assert.False(Stage.HasSecondPoint);
        Assert.InRange(Rooms.NoisePlace.X - before.X, 8f, 10f);
        Stage.MoveBy(StagePoint.Place, Vector3.UnitX);
        Assert.Equal(before.Y, Rooms.NoisePlace.Y);
        Assert.Equal("Passing car", Assert.Single(GoingOn).File);
    }

    [Fact]
    public void ANoiseThatPlaysOnceComesAgainAfterItsEcho()
    {
        Open("church");
        int before = editor.PlayedSounds.Count;
        editor.Play("wait 600 steps");

        Assert.InRange(editor.PlayedSounds.Count - before, 3, 7);
    }

    [Fact]
    public void AnotherBackdropAndBackChangesHowASoundIsPlayed()
    {
        Open("steady-rain");
        editor.Play("wait 30 steps");
        hand.Choose("Backdrop", 1);
        editor.Play("wait 30 steps");
        Assert.True(Stage.CanMove);
        Assert.Single(GoingOn);

        hand.Choose("Backdrop", 0);
        editor.Play("wait 30 steps");
        Assert.True(Stage.ShowsTones);
        Assert.Single(GoingOn);
    }

    [Fact]
    public void AFireIsHeardFromWhereItIsSeenAndEchoesInTheOldRoom()
    {
        SoundSpace space = new SoundMixer().Space;
        HearingPlace hearing = new(space);
        editor.Game.Open(editor.Game.Library.Find("effects/fire-and-blasts/campfire.json")!);
        editor.Play("wait 5 steps");
        EffectWish crackle = new(EffectWishKind.Sound) { Place = new Vector3(1f, 0f, 2f) };
        hearing.Listen(Stage);
        Assert.Equal(crackle.Place, hearing.FindPlaceOfWish(crackle)!.Value.Position);
        Assert.Null(space.ListenerRoom);

        EffectFile campfire = hand.File;
        Stage.Show(campfire, ArtStyle.Get(campfire.Style), BackdropKind.DustyRoom);
        hearing.Listen(Stage);
        Assert.NotNull(space.ListenerRoom);
        Assert.Same(space.ListenerRoom, hearing.FindPlaceOfWish(crackle)!.Value.Room);
    }

    [Theory]
    [InlineData("nature-and-ground/green-slime-2d", true, true)]
    [InlineData("nature-and-ground/footprints-in-snow", true, false)]
    [InlineData("water/quiet-river", true, false)]
    [InlineData("weather-and-sky/downpour", false, false)]
    [InlineData("weather-and-sky/downpour-2d", false, false)]
    public void WhatIsEverywhereHasNoPlace(string name, bool hasPlace, bool echoes)
    {
        SoundSpace space = new SoundMixer().Space;
        HearingPlace hearing = new(space);
        editor.Game.Open(editor.Game.Library.Find($"effects/{name}.json")!);
        editor.Play("wait 5 steps");
        hearing.Listen(Stage);

        Assert.Equal(hasPlace, hearing.FindPlaceOfEffect(Stage, Stage.HeardFile!).HasValue);
        Assert.Equal(echoes, space.ListenerRoom is not null);
    }

    [Fact]
    public void FarThunderIsAsLoudAsItsWishSays()
    {
        SoundSpace space = new SoundMixer().Space;
        HearingPlace hearing = new(space);
        editor.Game.Open(editor.Game.Library.Find("effects/weather-and-sky/thunderstorm.json")!);
        editor.Play("wait 5 steps");
        hearing.Listen(Stage);
        SoundPlace place = hearing.FindPlaceOfWish(
            new EffectWish(EffectWishKind.Sound) { Place = new Vector3(3000f, 0f, 0f), Distance = 3000f })!.Value;

        Assert.True(place.Reach >= 10f * 3000f);
    }

    [Fact]
    public void ANoiseThatIsDraggedMakesNoGarbage()
    {
        Open("bee");
        editor.Play("wait 60 steps");

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 60; step++)
            {
                Stage.MoveBy(StagePoint.Place, new Vector3(0.01f, 0f, 0f));
                Stage.Step(speed: 1f);
                Page.Sounds.Step(Stage);
            }
        });
    }

    private void Place(Vector2 noise, Vector2 listener)
    {
        Rooms.Move(isListener: false, noise);
        Rooms.Move(isListener: true, listener);
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find($"effects/sounds/{name}.json")!);
        editor.Play("wait 1 step");
    }
}
