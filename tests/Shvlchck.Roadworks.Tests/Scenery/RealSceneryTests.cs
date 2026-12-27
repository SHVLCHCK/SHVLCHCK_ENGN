// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Art;
using Shvlchck.Games.Roadworks.Cameras;
using Shvlchck.Games.Roadworks.Drawing;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Roads;
using Shvlchck.Games.Roadworks.Scenery;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Graphics;
using Shvlchck.Physics;
using Shvlchck.Roadworks.Tests.Racing;

namespace Shvlchck.Roadworks.Tests.Scenery;

/// <summary>What stands beside the roads of the real tracks.</summary>
public sealed class RealSceneryTests
{
    private static readonly IReadOnlyDictionary<string, ThingKind> Kinds = TestFiles.Game.Scenery.Kinds;

    public static TheoryData<string> TrackNames => RaceLab.TrackNames;

    [Theory]
    [MemberData(nameof(TrackNames))]
    public void NothingStandsOnTheRoad(string fileName)
    {
        Track track = RaceLab.Tracks[fileName];

        Assert.All(GetThingsInside(track), thing =>
        {
            RoadPlace road = track.Line.FindNearest(thing.Position).Place;
            Vector3 way = thing.Position - road.Middle;
            float gap = new Vector2(way.X, way.Z).Length() - road.HalfWidth;
            ThingKind kind = Kinds[thing.Kind];
            float needed = kind.SolidRadius is null ? kind.Width * thing.Size / 2f : TestFiles.Game.Scenery.LeastSolidGap;
            Assert.True(gap >= needed, $"The {thing.Kind} at {thing.Position} is only {gap} meters from the road.");
        });
    }

    /// <summary>
    /// The planner has its own lines. These begin elsewhere, as high as the real camera, and end in the middle of the road. A thin
    /// thing such as a lamp hides nothing.
    /// </summary>
    [Theory]
    [MemberData(nameof(TrackNames))]
    public void NothingHidesTheRoadAhead(string fileName)
    {
        Track track = RaceLab.Tracks[fileName];
        ChaseCameraSettings view = TestFiles.Game.Cameras.Views[0];
        PlacedThing[] things = [.. GetThingsInside(track).Where(thing => Kinds[thing.Kind] is { Width: >= 1f } kind && kind.Height * thing.Size > 1.2f)];

        for (float distance = 1f; distance < track.Line.Length; distance += 5f)
        {
            Vector3 eye = track.Line.GetPlace(distance - view.Distance).Middle + new Vector3(0f, 2.4f, 0f);

            for (float ahead = 12f; ahead < 50f; ahead += 9f)
            {
                Vector3 seen = track.Line.GetPlace(distance + ahead).Middle + new Vector3(0f, 0.5f, 0f);
                PlacedThing hiding = things.FirstOrDefault(thing => IsBetween(thing, eye, seen));
                Assert.True(hiding.Kind is null, $"The {hiding.Kind} at {hiding.Position} hides the road at {seen}.");
            }
        }
    }

    [Theory]
    [MemberData(nameof(TrackNames))]
    public void ATrackLooksTheSameEachTime(string fileName)
    {
        Track again = TestFiles.CreateTrack(TestFiles.Game.Tracks.Single(entry => entry.FileName == fileName));

        Assert.Equal(RaceLab.Tracks[fileName].Scenery, again.Scenery);
        Assert.True(again.HasSameShapeAs(RaceLab.Tracks[fileName]));
    }

    /// <summary>Whoever drives against a trunk must be stopped by it.</summary>
    [Theory]
    [MemberData(nameof(TrackNames))]
    public void SolidThingsStopACar(string fileName)
    {
        Track track = RaceLab.Tracks[fileName];
        PhysicsWorld world = new() { Gravity = Vector3.Zero };
        Surface solids = track.Surfaces[^1];
        world.Add(solids);
        PlacedThing[] things = [.. GetThingsInside(track).Where(thing => Kinds[thing.Kind].SolidRadius is not null)];

        Assert.NotEmpty(things);
        Assert.All(things, thing =>
        {
            Vector3 start = thing.Position + new Vector3(0f, 0.4f, 8f);
            LineHit? hit = world.LookAlong(start, -Vector3.UnitZ, 8f);
            Assert.NotNull(hit);
        });
    }

    [Theory]
    [MemberData(nameof(TrackNames))]
    public void ATrackHasOneArchAndItsFeetAreBesideTheRoad(string fileName)
    {
        Track track = RaceLab.Tracks[fileName];
        RoadPlace line = track.Gates[0].Place;
        ArchLook look = TestFiles.Game.Scenery.Arch;

        Vector3[] feet = [.. StartArch.GetFeet(line, track.Land.Strip.EdgeWidth, look)];

        Assert.Equal(2, feet.Length);
        Assert.All(feet, foot => Assert.True(Vector3.Distance(foot, line.Middle) - (look.TowerWidth / 2f) > line.HalfWidth + 1f));
        Assert.True(look.Clearance > 4f);
    }

    /// <summary>The sizes of a track's meshes decide how long it takes to draw them. 60 pictures a second need no more than this.</summary>
    [Theory]
    [MemberData(nameof(TrackNames))]
    public void ATrackHasAPictureOfAllItsParts(string fileName)
    {
        IReadOnlyList<MeshData> meshes = WorldPicture.CreatePlace(RaceLab.Tracks[fileName], TestFiles.Game);

        Assert.All(meshes, mesh => ShapeAssert.TrianglesFaceWhereTheirNormalsPoint(mesh.Vertices.ToArray()));
        Assert.InRange(meshes.Sum(mesh => mesh.Vertices.Length / 3), 100_000, 600_000);
    }

    [Fact]
    public void TheCountryBeginsBelowTheFence()
    {
        Track track = RaceLab.Tracks[TestFiles.Game.Tracks[1].FileName];

        Assert.All(track.Land.Outline, corner =>
            Assert.InRange(track.Backdrop.GetHeight(new Vector2(corner.X, corner.Z)), corner.Y - 1f, corner.Y - 0.1f));
        Assert.Equal(0f, track.Backdrop.GetDistance(track.Backdrop.Middle));
    }

    private static IEnumerable<PlacedThing> GetThingsInside(Track track)
    {
        return track.Scenery.Where(thing => track.Backdrop.GetDistance(new Vector2(thing.Position.X, thing.Position.Z)) == 0f);
    }

    private static bool IsBetween(PlacedThing thing, Vector3 eye, Vector3 seen)
    {
        ThingKind kind = Kinds[thing.Kind];
        Vector2 way = new(seen.X - eye.X, seen.Z - eye.Z);
        Vector2 toThing = new(thing.Position.X - eye.X, thing.Position.Z - eye.Z);
        float share = Math.Clamp(Vector2.Dot(toThing, way) / way.LengthSquared(), 0f, 1f);
        float height = float.Lerp(eye.Y, seen.Y, share);
        return Vector2.Distance(toThing, way * share) < kind.Width * thing.Size / 2f && height < thing.Position.Y + (kind.Height * thing.Size);
    }
}
