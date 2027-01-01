// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Story.PaintedPlaces;
using Shvlchck.Graphics;
using Shvlchck.PaintedPlaces;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Spaces.Tests.Story;

/// <summary>Walks through the painted places, with the real data.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class PaintedPlacesTests
{
    private const string Name = "story/painted-places";

    [Fact]
    public void TheWalkGoesThroughAllPlacesAndBeginsAgain()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        TourSpace space = game.Get<TourSpace>();
        List<string?> places = [space.Show.Name];

        for (int stop = 0; stop < 4; stop++)
        {
            game.Play("press change\nwait 100 steps");
            places.Add(space.Show.Name);
        }

        Assert.Equal(["hill-by-day", "hill-in-the-evening", "hill-at-night", "room", "hill-by-day"], places);
    }

    [Fact]
    public void AFireThatWasLitStillBurnsAfterAWalk()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        TourSpace space = game.Get<TourSpace>();
        game.Play("press change\npress change\nwait 10 steps");
        Assert.DoesNotContain("fire", space.Show.Things);

        WalkToThing(game, space, "move-left", "wood");
        game.Play("press use\nwait 1 step");
        Assert.Equal(("hill-with-a-fire", false), (space.Show.Name, space.Show.IsChangingPicture));
        Assert.Contains("fire", space.Show.Things);

        // Through the door and back out of the room.
        WalkToThing(game, space, "move-right", "house-door");
        game.Play("press use\nwait 100 steps");
        Assert.Equal("room", space.Show.Name);
        WalkToThing(game, space, "move-right", "room-door");
        game.Play("press use\nwait 100 steps");
        Assert.Equal("hill-with-a-fire", space.Show.Name);

        WalkToThing(game, space, "move-left", "fire");
        game.Play("press use\nwait 1 step");
        Assert.Equal("hill-at-night", space.Show.Name);
    }

    [Fact]
    public void AClickUsesAThingThatIsFarAway()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        TourSpace space = game.Get<TourSpace>();

        // The sun is 120 pixels to the left and 210 above the lower edge, in a view of 480 x 270 in a window of 1280 x 720.
        game.Play("move mouse to 320 160\npress press\nwait 1 step");

        Assert.Contains("thing of its own", space.TopText, StringComparison.Ordinal);
        WalkToPlace(game, space, "move-left", -120f);
        Assert.Null(space.NearThing);
    }

    [Fact]
    public void ThePlaceCanBeDimmedAndCalm()
    {
        using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name);
        TourSpace space = game.Get<TourSpace>();
        game.Play("press next-attack\npress walk-slowly");
        Assert.Equal((true, true), (space.Show.IsDimmed, space.Show.IsCalm));
        game.Play("press next-attack\npress walk-slowly");
        Assert.Equal((false, false), (space.Show.IsDimmed, space.Show.IsCalm));
    }

    /// <summary>Every place and every thing in the file can be reached, and the space knows what to say about each thing.</summary>
    [Fact]
    public void EveryPlaceOfTheDataCanBeShown()
    {
        GameData data = GameData.OpenFolder(Path.Combine(SpaceGames.Source, "data"));
        PaintedPlaceSet places = PaintedPlaceSet.Load(data, TourFile.PlacesFileName);
        TourFile tour = data.Read(TourFile.FileName, TourFile.Format);
        HashSet<string> facts = [.. tour.Things.Values.Select(thing => thing.Changes).OfType<string>()];
        string[] reached = [.. tour.Stops.Select(stop => stop.Place), .. tour.Stops.Select(stop => places.FindShown(stop.Place, facts))];
        Assert.Equal(places.Names.Order(), reached.Distinct().Order());

        PlaceShow show = new(places, stepsPerSecond: 60);

        foreach (string place in places.Names)
        {
            show.GoTo(place, isAtOnce: true);
            show.Step();
            Assert.Equal(place, show.Name);
            Assert.All(show.Things, thing => Assert.Contains(thing, tour.Things.Keys));
        }
    }

    [Fact]
    public void EveryPlaceLooksDifferentAndTheBlockIsInIt()
    {
        List<Color> pixels = [];
        _ = SavedPicture.Draw(() =>
        {
            using HeadlessGame<SpacesGame> game = SpaceGames.Start(Name, canTakeScreenshots: true);
            Image picture = game.TakeScreenshot();
            Color blue = picture.GetPixel(picture.Width / 2, picture.Height * 5 / 6);
            Assert.True(blue.Blue > 2f * blue.Red, $"The block has the color {blue}.");

            for (int stop = 0; stop < 4; stop++)
            {
                picture = game.TakeScreenshot();
                pixels.Add(picture.GetPixel(picture.Width / 2, picture.Height / 4));
                game.Play("press change\nwait 150 steps");
            }

            return picture;
        });

        Assert.Equal(pixels.Count, pixels.Distinct().Count());
    }

    private static void WalkToThing(HeadlessGame<SpacesGame> game, TourSpace space, string action, string thing)
    {
        game.PlayUntil($"hold {action} for 1 step", () => space.NearThing == thing);
    }

    private static void WalkToPlace(HeadlessGame<SpacesGame> game, TourSpace space, string action, float place)
    {
        game.PlayUntil($"hold {action} for 1 step", () => MathF.Abs(space.Place - place) < 3f);
    }
}
