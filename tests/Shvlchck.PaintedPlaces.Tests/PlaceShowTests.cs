// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.PaintedPlaces.Tests;

/// <summary>How a place looks at each moment, and how it goes from one to the next. Nothing is drawn here.</summary>
public sealed class PlaceShowTests : IDisposable
{
    private readonly TestPlaces folder = new();

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void TheFirstPlaceIsThereAtOnce()
    {
        PlaceShow show = folder.Show("hill-night");

        Assert.Equal(("hill-night", "hill-night", false), (show.Name, show.Goal, show.IsChangingPicture));
        Assert.Equal(["moon", "fire"], show.Things);
        Assert.Equal(50f, show.GetView(1f).Y);
        Assert.Equal(1f, show.ShownThings[0].GetPresence(1f));
        Assert.Equal(new Vector2(60f, 10f), show.ShownThings[1].GetCenter(1f));
    }

    [Fact]
    public void BetweenPlacesWithTheSamePictureNothingGetsDark()
    {
        PlaceShow show = folder.Show("hill-day");
        float day = show.GetLight(1f).Light.Red;
        show.GoTo("hill-night");
        List<float> lights = [];
        List<float> fire = [];

        for (int step = 0; step < 3 * TestPlaces.StepsPerSecond; step++)
        {
            show.Step();
            Assert.False(show.IsChangingPicture);
            lights.Add(show.GetLight(1f).Light.Red);
            fire.Add(show.ShownThings[0].GetCenter(1f).X);
        }

        Assert.Equal("hill-night", show.Name);
        Assert.True(lights[0] > 0.9f * day, $"The light jumped from {day} to {lights[0]}.");
        Assert.Equal(lights.OrderDescending(), lights);
        Assert.True(lights[^1] < 0.3f);

        // What is in both places glides, and what is new appears.
        Assert.True(fire[0] is > 20f and < 30f);
        Assert.Equal(60f, fire[^1], 0.1f);
        Assert.Equal(["fire", "moon"], show.Things);
        Assert.Equal(1f, show.ShownThings[1].GetPresence(1f), 0.01f);
        Assert.Equal(50f, show.GetView(1f).Y, 0.1f);
    }

    [Fact]
    public void AThingThatIsNotInTheNextPlaceFadesAway()
    {
        PlaceShow show = folder.Show("hill-night");
        show.GoTo("hill-day");

        Assert.Equal(["fire"], show.Things);
        Assert.Equal(2, show.ShownThings.Count);
        TestPlaces.Step(show, 0.1f);
        Assert.InRange(show.ShownThings[0].GetPresence(1f), 0.2f, 0.9f);
        TestPlaces.Step(show, 2f);
        Assert.Single(show.ShownThings);
    }

    [Fact]
    public void AThingThatComesBackWhileItFadesIsNotThereTwice()
    {
        PlaceShow show = folder.Show("hill-night");
        show.GoTo("hill-day");
        TestPlaces.Step(show, 0.1f);
        show.GoTo("hill-night");
        TestPlaces.Step(show, 2f);

        Assert.Equal(["moon", "fire"], show.Things);
        Assert.Equal(2, show.ShownThings.Count);
        Assert.Equal(1f, show.ShownThings[0].GetPresence(1f), 0.01f);
    }

    [Fact]
    public void AnotherPictureComesInTheDarkestMoment()
    {
        PlaceShow show = folder.Show("hill-night");
        show.GoTo("room");
        Assert.Equal(("hill-night", "room", true), (show.Name, show.Goal, show.IsChangingPicture));
        float darkest = 1f;

        while (show.Name == "hill-night")
        {
            show.Step();
            darkest = show.GetLight(1f).Mood.Tint.Blue;
        }

        // A weak contrast would make the black gray.
        Assert.Equal((0f, 1f), (darkest, show.GetLight(1f).Mood.Contrast));
        Assert.True(show.IsChangingPicture);
        Assert.Equal(["cup"], show.Things);
        Assert.Equal(80f, show.GetView(1f).Y, 0.5f);
        Assert.NotEqual(0, show.Pieces.Count);
        Assert.NotEqual(0, show.Air[0].Cloud.Count);

        TestPlaces.Step(show, 3f);
        Assert.False(show.IsChangingPicture);
        Assert.Equal((1f, 0.8f), (show.GetLight(1f).Mood.Tint.Blue, show.GetLight(1f).Mood.Contrast));
        Assert.Equal(20f, show.GetView(1f).Y, 0.1f);
        Assert.Equal(0, show.Pieces.Count);
    }

    [Fact]
    public void WhoeverTurnsBackInTimeStaysThere()
    {
        PlaceShow show = folder.Show("hill-day");
        show.GoTo("room");
        TestPlaces.Step(show, 0.2f);
        show.GoTo("hill-day");
        TestPlaces.Step(show, 1f);

        Assert.Equal(("hill-day", "hill-day", false), (show.Name, show.Goal, show.IsChangingPicture));
    }

    [Fact]
    public void AfterLoadingEverythingIsThereAtOnce()
    {
        PlaceShow show = folder.Show("hill-day");
        show.GoTo("room", isAtOnce: true);

        Assert.Equal(("room", false), (show.Name, show.IsChangingPicture));
        Assert.Equal(20f, show.GetView(1f).Y);
        Assert.Equal(0, show.Pieces.Count);
    }

    [Fact]
    public void EveryPlaceCanFollowEveryOther()
    {
        PlaceShow show = folder.Show("room");

        foreach (string from in show.Places.Names)
        {
            foreach (string to in show.Places.Names)
            {
                show.GoTo(from);
                TestPlaces.Step(show, 2.5f);
                show.GoTo(to);
                TestPlaces.Step(show, 2.5f);

                Assert.Equal(to, show.Name);
                Assert.Equal((show.Places.GetPlace(to).Things ?? []).Select(thing => thing.Thing).Order(), show.Things.Order());
            }
        }
    }

    [Fact]
    public void ADimmedPlaceIsDarkerAndDoesNotDarkenTheNextOneTwice()
    {
        PlaceShow show = folder.Show("hill-day");
        show.IsDimmed = true;
        TestPlaces.Step(show, 2f);
        Assert.Equal(0.5f, show.GetLight(1f).Light.Red, 0.01f);
        Assert.Equal(0.3f, show.GetLight(1f).DarkCorners, 0.01f);

        show.GoTo("hill-night");
        show.Step();

        Assert.InRange(show.GetLight(1f).Light.Red, 0.45f, 0.5f);
    }

    [Fact]
    public void TheViewGoesAsideAndNearThingsMoveMore()
    {
        PlaceShow show = folder.Show("hill-night");
        TestPlaces.Step(show, 2f, aside: 1f);

        Assert.Equal(40f, show.GetView(1f).X, 0.1f);
        Vector2 moon = show.FindMiddle(show.ShownThings[0], show.Picture!, 1f) - show.GetView(1f);
        Vector2 fire = show.FindMiddle(show.ShownThings[1], show.Picture!, 1f) - show.GetView(1f);
        Assert.Equal(-60f, moon.X, 0.1f);
        Assert.Equal(60f - 20f, fire.X, 0.1f);

        // People move with 0.9 of the view, and always stand on its lower edge.
        Vector2 feet = show.FindFeet(10f, 1f);
        Assert.Equal(10f - 36f, feet.X - show.GetView(1f).X, 0.1f);
        Assert.Equal(show.GetView(1f).Y, feet.Y);
        Assert.Throws<ArgumentException>(() => show.Step(1.5f));
    }

    [Fact]
    public void TheMouseFindsTheThingInFront()
    {
        PlaceShow show = folder.Show("hill-day");

        // The fire is 10 wide and 20 high, and stands 20 to the right of the middle.
        Assert.Equal("fire", show.FindThing(new Vector2(120f, 90f), TestPlaces.Screen));
        Assert.Null(show.FindThing(new Vector2(130f, 90f), TestPlaces.Screen));
        Assert.Null(show.FindThing(new Vector2(40f, 30f), TestPlaces.Screen));
        show.GoTo("room");
        Assert.Null(show.FindThing(new Vector2(120f, 90f), TestPlaces.Screen));
    }

    [Fact]
    public void WhoeverWalksFindsTheNearestThing()
    {
        PlaceShow show = folder.Show("hill-night");

        Assert.Equal("fire", show.FindThingNear(40f, 20f));
        Assert.Null(show.FindThingNear(40f, 10f));
        Assert.Equal("moon", show.FindThingNear(-10f, 200f));
        Assert.Equal("fire", show.FindThingNear(-10f, 200f, name => name != "moon"));
        show.GoTo("hill-day");
        Assert.Equal("fire", show.FindThingNear(-60f, 200f));
        show.GoTo("room");
        Assert.Null(show.FindThingNear(40f, 200f));
    }

    [Fact]
    public void CalmMovementsStandStill()
    {
        PlaceShow calm = folder.Show("hill-night");
        calm.IsCalm = true;
        PlaceShow usual = folder.Show("hill-night");
        float[] flickers = [.. Enumerable.Range(0, 60).Select(_ =>
        {
            usual.Step();
            return usual.GetFlicker(0.3f, 1);
        })];
        calm.Shake(5f, 1f);
        TestPlaces.Step(calm, 0.1f, aside: 1f);

        Assert.True(flickers.Distinct().Count() > 10);
        Assert.Equal(1f, calm.GetFlicker(0.3f, 1));
        Assert.Equal((Vector2.Zero, 0f), (calm.GetShake(1f), calm.GetView(1f).X));

        calm.GoTo("room");
        usual.GoTo("room");
        TestPlaces.Step(calm, 5f);
        TestPlaces.Step(usual, 5f);
        Assert.InRange(calm.Air[0].Cloud.Count / (float)usual.Air[0].Cloud.Count, 0.35f, 0.65f);
        Assert.Equal(20f, calm.GetView(1f).Y);
    }

    [Fact]
    public void AnUnknownPlaceIsReported()
    {
        PlaceShow show = new(folder.Load(), TestPlaces.StepsPerSecond);

        Assert.Null(show.Name);
        show.Step();
        Assert.Contains("hill-day, hill-night, room", Assert.Throws<ArgumentException>(() => show.GoTo("garden")).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        PlaceShow show = folder.Show("room");
        TestPlaces.Step(show, 5f);

        GarbageCheck.AssertMakesNone(() => TestPlaces.Step(show, 1f, aside: 0.5f));
    }
}
