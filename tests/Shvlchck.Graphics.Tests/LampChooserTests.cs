// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

/// <summary>Checks which lamps get a place when there are more than a picture can show.</summary>
public sealed class LampChooserTests
{
    private const float AspectRatio = 16f / 9f;

    private readonly LampChooser chooser = new();
    private readonly LampLight[] places = new LampLight[Lamp.MostInSpace];

    [Fact]
    public void AllLampsShineFullyWhileThereAreEnoughPlaces()
    {
        Lamp[] street = CreateStreet(Lamp.MostInSpace);

        int count = chooser.Choose(street, CreateCamera(10f), AspectRatio, places);

        Assert.Equal(Lamp.MostInSpace, count);
        Assert.All(places, place => Assert.Equal(1f, place.Light.X, tolerance: 0.0001f));
    }

    [Fact]
    public void ALampWhoseLightCannotBeSeenTakesNoPlace()
    {
        Lamp behind = new(5f) { Position = new Vector3(0f, 0f, 100f) };
        Lamp farAside = new(5f) { Position = new Vector3(300f, 0f, 0f) };
        Lamp visible = new(5f);

        int count = chooser.Choose([behind, farAside, visible], CreateCamera(0f), AspectRatio, places);

        Assert.Equal(1, count);
        Assert.Equal(Vector3.Zero, places[0].Position);
    }

    [Fact]
    public void TheLampsThatMatterMostGetThePlaces()
    {
        Lamp[] lamps = CreateStreet(200);
        lamps[150] = lamps[150] with { Strength = 50f };

        int count = chooser.Choose(lamps, CreateCamera(0f), AspectRatio, places);

        Assert.InRange(count, 20, Lamp.MostInSpace);
        Assert.Contains(places[..count], place => place.Light.X > 49f);
    }

    /// <summary>The camera flies along a street with 200 lamps in very small steps. No lamp may change by a visible amount in one of them.</summary>
    [Fact]
    public void NothingJumpsWhileTheCameraMoves()
    {
        const int Steps = 4000;
        const float StepLength = 0.02f;
        const float MostChange = 0.05f;
        Lamp[] street = CreateStreet(200);
        Dictionary<Vector3, float> before = Look(street, 0f);
        int changes = 0;

        for (int step = 1; step < Steps; step++)
        {
            Dictionary<Vector3, float> now = Look(street, -step * StepLength);

            foreach (Vector3 place in before.Keys.Union(now.Keys))
            {
                float change = MathF.Abs(now.GetValueOrDefault(place) - before.GetValueOrDefault(place));
                Assert.InRange(change, 0f, MostChange);
            }

            changes += now.Keys.Except(before.Keys).Count();
            before = now;
        }

        // Otherwise nothing was tested.
        Assert.True(changes > 10);
    }

    [Fact]
    public void ChoosingMakesNoGarbage()
    {
        Lamp[] street = CreateStreet(200);
        CameraPose camera = CreateCamera(0f);
        chooser.Choose(street, camera, AspectRatio, places);

        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        chooser.Choose(street, camera, AspectRatio, places);

        Assert.Equal(allocatedBefore, GC.GetAllocatedBytesForCurrentThread());
    }

    /// <summary>Two rows of lamps that go away from the camera. The rows are not quite alike, so that no two lamps matter the same.</summary>
    private static Lamp[] CreateStreet(int count)
    {
        return
        [
            .. Enumerable.Range(0, count).Select(index => new Lamp(10f)
            {
                Position = new Vector3(index % 2 == 0 ? -5f : 5.5f, 4f, -3f * index),
            }),
        ];
    }

    private static CameraPose CreateCamera(float z)
    {
        return new CameraPose(
            new Camera { View = CameraView.Perspective, Target = new Vector3(0f, 2f, z), ViewHeight = 10f }, new ScreenSize(1600, 900));
    }

    private Dictionary<Vector3, float> Look(Lamp[] lamps, float z)
    {
        int count = chooser.Choose(lamps, CreateCamera(z), AspectRatio, places);
        Assert.InRange(count, 1, Lamp.MostInSpace);
        return places[..count].ToDictionary(place => place.Position, place => place.Light.X);
    }
}
