// 261229_code
// 261229_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Water in the view: clicks that make rings, a camera that somebody turns, and the places with water.</summary>
public sealed class WaterTests : IDisposable
{
    private const string Folder = "effects/water/";
    private const float PoolHeight = -0.12f;
    private const float PuddleHeight = -0.014f;

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1440, 860));

    private readonly EditorHand hand;

    public WaterTests()
    {
        hand = new EditorHand(editor);
        hand.Play("wait 2 steps");
    }

    private EffectStage Stage => editor.Game.EffectPage.Stage;

    private ScreenArea View => editor.Game.EffectPage.ViewArea;

    private ScreenSize ViewSize => new((int)View.Width, (int)View.Height);

    /// <summary>The camera looks at the middle, where every place has water.</summary>
    private Vector2 MiddleOfWater => new(View.Left + (View.Width / 2f), View.Top + (View.Height * 0.62f));

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [InlineData("mountain-lake")]
    [InlineData("muddy-pond")]
    [InlineData("swimming-pool")]
    [InlineData("puddle")]
    public void AClickOnTheWaterMakesRingsThatComeToRest(string name)
    {
        Open(name);
        string before = hand.Document.History.Current;
        Assert.True(Stage.HasWater);
        Assert.False(Stage.HasRings);

        hand.ClickAt(MiddleOfWater);
        Assert.True(Stage.HasRings);

        for (int step = 0; step < 60 * 60 && Stage.HasRings; step++)
        {
            Stage.Step(speed: 1f);
        }

        Assert.False(Stage.HasRings);
        Assert.Same(before, hand.Document.History.Current);
    }

    [Fact]
    public void AClickBesideTheWaterDoesNothing()
    {
        Open("swimming-pool");

        // In the upper corner is the garden, and at the lower edge the terrace.
        Assert.False(Stage.TouchWaterAt(new Vector2(4f, 4f), ViewSize));
        Assert.False(Stage.TouchWaterAt(new Vector2(4f, ViewSize.Height - 4f), ViewSize));
        Assert.False(Stage.HasRings);
        Assert.True(Stage.TouchWaterInMiddle());
        Assert.True(Stage.HasRings);
    }

    [Fact]
    public void DraggingTurnsTheCameraAndMakesNoRings()
    {
        Open("mountain-lake");
        Vector2 middle = MiddleOfWater;
        Vector2? before = FindMiddleOfLake();

        hand.Play(Write($"move mouse to {middle.X:0} {middle.Y:0}\nwait 1 step\nhold press for 2 steps\nmove mouse to {middle.X + 160f:0} {middle.Y + 60f:0}\nhold press for 2 steps\nwait 2 steps"));

        Assert.False(Stage.HasRings);
        Assert.False(Stage.IsCameraHeld);
        Assert.NotEqual(before, FindMiddleOfLake());
    }

    [Fact]
    public void ASliderLeavesTheRingsAndPlayingAgainTakesThemAway()
    {
        Open("mountain-lake");
        hand.ClickAt(MiddleOfWater);

        hand.Document.History.Change("Strength", EffectEdits.SetMultiplier(hand.Document.History.Current, "strength", 2f));
        editor.Play("wait 2 steps");
        Assert.True(Stage.HasRings);

        Stage.Restart();
        Assert.False(Stage.HasRings);
    }

    [Fact]
    public void AnotherPlaceBeginsWithCalmWater()
    {
        Open("mountain-lake");
        hand.ClickAt(MiddleOfWater);

        hand.Choose("Backdrop", 1);

        Assert.Equal(BackdropKind.Pool, Stage.Backdrop);
        Assert.False(Stage.HasRings);
    }

    [Theory]
    [InlineData(0f, 5f, 10f)]
    [InlineData(20f, 1f, 8f)]
    [InlineData(40f, 5f, 10f)]
    public void TheCameraGoesDownToTheWaterAndUpAgain(float moment, float height, float distance)
    {
        CameraEntry entry = new() { Distance = 10f, Height = 5f, TargetHeight = 1f, LowHeight = 1f, LowDistance = 8f, LowSeconds = 40f };

        CameraEntry lowered = SpaceView.Lower(entry, moment);

        Assert.Equal(height, lowered.Height, 0.001f);
        Assert.Equal(distance, lowered.Distance, 0.001f);
    }

    [Theory]
    [InlineData(-500f)]
    [InlineData(0f)]
    [InlineData(500f)]
    public void ARaisedCameraKeepsItsDistanceAndNeverGoesBelowItsLowestPlace(float degrees)
    {
        CameraEntry entry = new() { Distance = 10f, Height = 5f, TargetHeight = 1f, LowHeight = 0.5f };

        CameraEntry raised = SpaceView.Raise(entry, degrees);

        float Measure(CameraEntry camera) => new Vector2(camera.Distance, camera.Height - camera.TargetHeight).Length();
        Assert.Equal(Measure(entry), Measure(raised), 0.001f);
        Assert.True(raised.Height >= 0.499f);
        Assert.True(raised.Distance > 1f);
    }

    [Fact]
    public void ThereIsWaterOnlyWhereTheGroundIsBelowIt()
    {
        WaterPlaceShape lake = LakeShape.Create();
        WaterPlaceShape yard = PuddleShape.Create(PuddleHeight);

        foreach (Vector2 place in FindPlaces(lake.Reach).Where(lake.IsWater))
        {
            Assert.True(LakeShape.FindGround(place) < 0f, $"The lake has water at {place}, where the ground is higher.");
        }

        Assert.All(FindPlaces(yard.Reach), place => Assert.Equal(PuddleShape.FindGround(place) < PuddleHeight - 0.002f, yard.IsWater(place)));
    }

    [Fact]
    public void RocksAndPostsStandInTheLake()
    {
        WaterPlaceShape lake = LakeShape.Create();

        // In deep enough water there would be no gap without them.
        Assert.Contains(FindPlaces(lake.Reach), place => LakeShape.FindGround(place) < -0.6f && !lake.IsWater(place));
        Assert.True(lake.IsWater(Vector2.Zero));
    }

    [Fact]
    public void ThePoolHasWaterFromWallToWall()
    {
        WaterPlaceShape pool = PoolShape.Create(PoolHeight);

        Assert.All(FindPlaces(pool.Reach * 0.99f), place => Assert.True(pool.IsWater(place)));
        Assert.False(pool.IsWater(pool.Reach * 1.01f));
    }

    [Fact]
    public void TheGroundLooksUpEverywhere()
    {
        foreach (MeshData ground in (MeshData[])[LakeShape.Create().Ground, PuddleShape.Create(PuddleHeight).Ground])
        {
            for (int corner = 0; corner < ground.Indices.Length; corner += 3)
            {
                Vector3 first = FindCorner(corner);
                float up = Vector3.Cross(FindCorner(corner + 1) - first, FindCorner(corner + 2) - first).Y;
                Assert.True(up > -0.0001f, $"The triangle at {first} looks down.");
            }

            Vector3 FindCorner(int index) => ground.Vertices[ground.Indices[index]].Position;
        }
    }

    [Fact]
    public void ThePicturesOfTheGroundFitTogether()
    {
        foreach (Image picture in (Image[])[GroundPicture.PaintPebbles(), GroundPicture.PaintCobbles(), GroundPicture.PaintTiles()])
        {
            float atEdge = Measure(picture, picture.Width - 1);
            float inside = Enumerable.Range(0, picture.Width - 1).Max(column => Measure(picture, column));

            Assert.True(atEdge <= inside + 0.01f, $"The edge differs by {atEdge}, and two neighbors by {inside} or less.");
        }

        static float Measure(Image picture, int column)
        {
            int next = (column + 1) % picture.Width;
            return Enumerable.Range(0, picture.Height).Sum(line => MathF.Abs(picture.GetPixel(column, line).Red - picture.GetPixel(next, line).Red));
        }
    }

    private static IEnumerable<Vector2> FindPlaces(Vector2 reach)
    {
        const int Places = 90;

        for (int y = 0; y <= Places; y++)
        {
            for (int x = 0; x <= Places; x++)
            {
                yield return reach * new Vector2((x * 2f / Places) - 1f, (y * 2f / Places) - 1f);
            }
        }
    }

    private Vector2? FindMiddleOfLake()
    {
        // The hut is beside the middle, so turning the camera moves it.
        return Stage.FindInView(StagePoint.Second, ViewSize);
    }

    private void Open(string name)
    {
        editor.Game.Open(editor.Game.Library.Find($"{Folder}{name}.json")!);
        editor.Play("wait 3 steps");
    }

    private static string Write(FormattableString text)
    {
        return text.ToString(CultureInfo.InvariantCulture);
    }
}
