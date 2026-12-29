// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Builds a valley with a river, a small waterfall, rocks and trees. The river comes from behind and leaves to the right.</summary>
internal static class RiverShape
{
    /// <summary>How far the water falls. The effect of the waterfall is made for it.</summary>
    public const float FallHeight = 1.6f;

    /// <summary>How wide the river is where it falls.</summary>
    public const float FallWidth = 4.4f;

    private const float PictureSize = 2.2f;
    private const float FineCell = 0.3f;
    private const float FineReach = 13f;
    private const float Reach = 150f;
    private const float SurfaceCell = 0.16f;

    /// <summary>The ground below the edge begins a little before it, so that no rock comes through the falling water.</summary>
    private const float BehindFall = 0.45f;

    /// <summary>What floats meets the ground up to so far from the river.</summary>
    private const float GroundBesideRiver = 1.6f;

    /// <summary>The way of the water. At its fall, it goes straight to the front, as the effect of the waterfall does.</summary>
    private static readonly RiverPoint[] Points =
    [
        new(new Vector3(-36f, 2.55f, -50f), 5f),
        new(new Vector3(-13f, 2.35f, -30f), 4.6f),
        new(new Vector3(0f, 2.2f, -15f), 4.2f),
        new(new Vector3(0f, 2.05f, -5f), FallWidth) { Fall = FallHeight },
        new(new Vector3(0f, 0.36f, 3f), 5.4f),
        new(new Vector3(6f, 0.25f, 9.5f), 3.2f),
        new(new Vector3(16f, 0.1f, 14f), 4.4f),
        new(new Vector3(30f, 0f, 13f), 5f),
        new(new Vector3(52f, -0.1f, 24f), 5f),
    ];

    /// <summary>Rocks in the water: how far they are along the river from its fall, how far to the right of its middle, and how wide and high they are.</summary>
    private static readonly (float Along, float Right, float Width, float Above)[] RocksInWater =
    [
        (-8.5f, -0.9f, 1.3f, 0.35f),
        (-4.2f, 1.1f, 1f, 0.3f),
        (3.8f, -1.5f, 1.5f, 0.5f),
        (5.6f, 1.2f, 1.1f, 0.35f),
        (8.4f, -0.3f, 1.25f, 0.4f),
        (10.6f, 1f, 0.8f, 0.25f),
        (12.4f, -0.8f, 0.95f, 0.3f),
        (17f, 0.7f, 1.2f, 0.35f),
    ];

    /// <summary>The river without its rocks, for the ground.</summary>
    private static readonly River Bed = new(Points);
    private static readonly float FallDistance = FindFall();

    public static WaterPlaceShape Create()
    {
        RandomNumbers random = new(seed: 89);
        ShapeBuilder rocks = new();
        RiverRock[] inWater = AddRocks(rocks, random);
        River river = new(Points, inWater);
        MeshData ground = CreateGround();
        (MeshData bed, MeshData land) = LandColors.Split(ground, IsPebbles);
        MeshData solid = rocks.CreateMesh();
        ShapeBuilder things = new();
        AddCliff(things, random);
        AddTrees(things, random);
        AddGrass(things, random);
        return new WaterPlaceShape
        {
            Ground = bed,
            GroundPicture = GroundPicture.PaintPebbles(),
            Things = [solid, land, things.CreateMesh()],
            Water = river.CreateSurface(SurfaceCell),
            River = river,
            Fall = river.GetPlace(FallDistance) with { Position = river.GetPlace(FallDistance).Position - new Vector3(0f, FallHeight, 0f) },
            Solid = [.. FindTriangles(ground).Where(IsNearRiver), .. FindTriangles(solid)],
            IsWater = river.IsWater,
            Corner = new Vector2(-12f, -14f),
            Size = new Vector2(29f, 32f),
            Floats = CreateLogs(river, random),
        };
    }

    /// <summary>Gives the height of the ground at an X and Z.</summary>
    internal static float FindGround(Vector2 place)
    {
        const float Depth = 0.75f;
        const float DeeperBelowFall = 0.7f;
        (float along, float aside, float halfWidth) = FindNearest(place);
        float fromBank = aside - halfWidth;
        float water = FindLevel(along, MathF.Max(fromBank, 0f));

        if (fromBank < 0f)
        {
            float belowFall = along - FallDistance;
            float hollow = belowFall > -BehindFall ? DeeperBelowFall * MathF.Exp(-belowFall * belowFall / 14f) : 0f;
            float bumps = (HeightNoise.FindRough(place * 0.9f) - 0.5f) * 0.3f;
            return water + 0.07f - ((Depth + hollow + bumps) * HeightNoise.Smooth(-fromBank / 1.5f));
        }

        float bank = 0.07f + (0.45f * HeightNoise.Smooth(fromBank / 1.8f)) + (0.05f * MathF.Min(fromBank, 24f));
        float hills = 2.2f * HeightNoise.Smooth((fromBank - 2f) / 12f) * HeightNoise.FindRough(place * 0.13f);
        float share = HeightNoise.Smooth((fromBank - 14f) / 80f);
        float mountains = share * ((34f * HeightNoise.Find((place * 0.026f) + new Vector2(2.7f, 6.4f))) + (9f * HeightNoise.FindRough(place * 0.07f)));
        return water + bank + hills + mountains;
    }

    /// <summary>Gives how high the river is beside a place. Far from the fall, the ground does not jump there but slopes.</summary>
    private static float FindLevel(float along, float fromBank)
    {
        const float SoftenedPerUnit = 1.1f;
        float edge = FallDistance - BehindFall;
        float upper = Bed.GetPlace(MathF.Min(along, FallDistance)).Position.Y;
        float lower = Bed.GetPlace(MathF.Max(along, FallDistance + 0.01f)).Position.Y;
        float width = MathF.Max(fromBank * SoftenedPerUnit, 0.001f);
        return float.Lerp(upper, lower, HeightNoise.Smooth(((along - edge) / width) + 0.5f));
    }

    private static float FindFall()
    {
        const float Step = 0.05f;
        float before = Bed.GetPlace(0f).Position.Y;

        for (float distance = Step; distance < Bed.Length; distance += Step)
        {
            float now = Bed.GetPlace(distance).Position.Y;

            if (before - now > FallHeight / 2f)
            {
                return FindEdge(distance - Step, distance);
            }

            before = now;
        }

        throw new InvalidOperationException("The river has no fall.");
    }

    private static float FindEdge(float above, float below)
    {
        const int Halvings = 12;
        float middleHeight = (Bed.GetPlace(above).Position.Y + Bed.GetPlace(below).Position.Y) / 2f;

        for (int halving = 0; halving < Halvings; halving++)
        {
            float middle = (above + below) / 2f;
            (above, below) = Bed.GetPlace(middle).Position.Y > middleHeight ? (middle, below) : (above, middle);
        }

        return above;
    }

    /// <summary>Finds the nearest place in the middle of the river: how far along it is, how far away, and how wide the river is there.</summary>
    private static (float Along, float Aside, float HalfWidth) FindNearest(Vector2 place)
    {
        float nearest = 0f;
        float least = float.MaxValue;

        for (int index = 0; index < Middle.Length; index++)
        {
            float distance = Vector2.DistanceSquared(place, Middle[index]);

            if (distance < least)
            {
                (least, nearest) = (distance, index * MiddleStep);
            }
        }

        // The places are some way apart, so go along the river to the one that is straight beside.
        RiverPlace found = Bed.GetPlace(nearest);
        Vector2 way = place - new Vector2(found.Position.X, found.Position.Z);
        float along = Math.Clamp(nearest + Math.Clamp(Vector2.Dot(way, found.Direction), -MiddleStep, MiddleStep), 0f, Bed.Length);
        RiverPlace beside = Bed.GetPlace(along);
        return (along, Vector2.Distance(place, new Vector2(beside.Position.X, beside.Position.Z)), beside.Width / 2f);
    }

    private const float MiddleStep = 0.5f;

    private static readonly Vector2[] Middle =
    [
        .. Enumerable.Range(0, (int)(Bed.Length / MiddleStep) + 1).Select(index => Bed.GetPlace(index * MiddleStep).Position).Select(place => new Vector2(place.X, place.Z)),
    ];

    /// <summary>The ground is a net whose lines are near each other in the middle and far apart outside.</summary>
    private static MeshData CreateGround()
    {
        float[] lines = CreateLines();
        float[,] heights = new float[lines.Length, lines.Length];
        MeshVertex[] vertices = new MeshVertex[lines.Length * lines.Length];
        List<int> corners = [];

        Parallel.For(0, lines.Length, row =>
        {
            for (int column = 0; column < lines.Length; column++)
            {
                heights[row, column] = FindGround(new Vector2(lines[column], lines[row]));
            }
        });

        for (int row = 0; row < lines.Length; row++)
        {
            for (int column = 0; column < lines.Length; column++)
            {
                Vector2 place = new(lines[column], lines[row]);
                float height = heights[row, column];
                (float along, float aside, float halfWidth) = FindNearest(place);
                float above = height - FindLevel(along, MathF.Max(aside - halfWidth, 0f));
                Color color = LandColors.Find(place, above, FindSteepness(heights, lines, row, column), snowFrom: 27f);
                vertices[(row * lines.Length) + column] = new MeshVertex(new Vector3(place.X, height, place.Y), place / PictureSize, color);

                if (row > 0 && column > 0)
                {
                    int here = (row * lines.Length) + column;
                    corners.AddRange([here, here - lines.Length, here - lines.Length - 1, here, here - lines.Length - 1, here - 1]);
                }
            }
        }

        return new MeshData(vertices, [.. corners]);
    }

    private static float[] CreateLines()
    {
        const float Growth = 1.07f;
        List<float> right = [];
        float cell = FineCell;

        for (float place = FineCell / 2f; place < Reach; place += cell)
        {
            right.Add(place);
            cell = place > FineReach ? cell * Growth : cell;
        }

        return [.. right.Select(place => -place).Reverse(), .. right];
    }

    private static float FindSteepness(float[,] heights, float[] lines, int row, int column)
    {
        (int left, int right) = (Math.Max(column - 1, 0), Math.Min(column + 1, lines.Length - 1));
        (int back, int front) = (Math.Max(row - 1, 0), Math.Min(row + 1, lines.Length - 1));
        return new Vector2(
            (heights[row, right] - heights[row, left]) / (lines[right] - lines[left]),
            (heights[front, column] - heights[back, column]) / (lines[front] - lines[back])).Length();
    }

    private static RiverRock[] AddRocks(ShapeBuilder shape, RandomNumbers random)
    {
        const float PartAtWater = 0.42f;
        RiverRock[] rocks = new RiverRock[RocksInWater.Length];

        for (int index = 0; index < rocks.Length; index++)
        {
            (float along, float right, float width, float above) = RocksInWater[index];
            RiverPlace middle = Bed.GetPlace(FallDistance + along);
            Vector2 place = FindBeside(middle, right);
            float ground = FindGround(place);
            PutAt(shape, place, ground, random);
            PlantShapes.AddRock(shape, middle.Position.Y + above - ground, width, LandColors.FindGray(random), random);
            rocks[index] = new RiverRock(place, width * PartAtWater);
        }

        AddRocksAtBanks(shape, random);
        shape.Place = Matrix4x4.Identity;
        return rocks;
    }

    private static void AddRocksAtBanks(ShapeBuilder shape, RandomNumbers random)
    {
        const int Rocks = 130;

        for (int rock = 0; rock < Rocks; rock++)
        {
            RiverPlace middle = Bed.GetPlace(random.NextFloat(FallDistance - 16f, FallDistance + 26f));
            float side = random.NextBool(0.5f) ? 1f : -1f;
            Vector2 place = FindBeside(middle, side * ((middle.Width / 2f) + random.NextFloat(0.05f, 1.5f)));
            float width = random.NextFloat(0.2f, 0.8f);
            PutAt(shape, place, FindGround(place) - (width * 0.12f), random);
            PlantShapes.AddRock(shape, width * 0.6f, width, LandColors.FindGray(random), random);
        }
    }

    /// <summary>Large rocks at both ends of the edge over which the water falls, and a few behind it.</summary>
    private static void AddCliff(ShapeBuilder shape, RandomNumbers random)
    {
        RiverPlace edge = Bed.GetPlace(FallDistance - (BehindFall / 2f));
        float foot = edge.Position.Y - FallHeight;

        foreach ((float right, float along, float width, float top) in (ReadOnlySpan<(float, float, float, float)>)
            [
                (-2.75f, 0f, 1.9f, 0.55f), (2.8f, 0.1f, 2.1f, 0.45f), (-4.1f, 0.35f, 2.2f, 0.3f), (4.2f, 0.3f, 2.3f, 0.5f),
                (-3.1f, 1.3f, 1.4f, -0.75f), (3.2f, 1.4f, 1.5f, -0.6f), (-5.6f, 0.6f, 1.9f, 0f), (5.8f, 0.8f, 2f, 0.1f),
            ])
        {
            Vector2 place = FindBeside(edge, right) + (edge.Direction * along);
            float bottom = foot - 0.5f;
            PutAt(shape, place, bottom, random);
            PlantShapes.AddRock(shape, edge.Position.Y + top - bottom, width, LandColors.FindGray(random), random);
        }

        shape.Place = Matrix4x4.Identity;
    }

    /// <summary>Pebbles are in the water and beside it. Farther away, grass covers them.</summary>
    private static bool IsPebbles(Vector3 place)
    {
        (float along, float aside, float halfWidth) = FindNearest(new Vector2(place.X, place.Z));
        return LandColors.IsPebbles(new Vector2(place.X, place.Z), place.Y - FindLevel(along, MathF.Max(aside - halfWidth, 0f)));
    }

    private static void AddGrass(ShapeBuilder shape, RandomNumbers random)
    {
        const int Tufts = 5200;
        const float Around = 15f;

        for (int tuft = 0; tuft < Tufts; tuft++)
        {
            Vector2 place = new(random.NextFloat(-Around, Around), random.NextFloat(-Around, Around - 2f));
            Vector3 root = new(place.X, FindGround(place), place.Y);

            if (!IsPebbles(root))
            {
                PlantShapes.AddGrass(shape, root, LandColors.FindGrass(place), random);
            }
        }
    }

    private static void AddTrees(ShapeBuilder shape, RandomNumbers random)
    {
        const int Trees = 260;
        const float NearestTree = 3.8f;
        const float NearestTreeInFront = 9f;

        for (int tree = 0; tree < Trees; tree++)
        {
            float share = random.NextFloat();
            RiverPlace middle = Bed.GetPlace(random.NextFloat(0f, Bed.Length));
            float side = random.NextBool(0.5f) ? 1f : -1f;
            Vector2 place = FindBeside(middle, side * ((middle.Width / 2f) + NearestTree + (share * share * 55f)));
            (_, float aside, float halfWidth) = FindNearest(place);
            float height = random.NextFloat(4.5f, 10f);
            bool isInFront = place.Y > -9f;
            bool isInView = place.Y > 1f && place.X < 18f;

            // The camera turns around the front of the valley, and the river comes back in its bends.
            if (aside - halfWidth < (isInFront ? NearestTreeInFront : NearestTree) || isInView)
            {
                continue;
            }

            PutAt(shape, place, FindGround(place), random);

            if (random.NextBool(0.35f))
            {
                PlantShapes.AddRoundTree(shape, height * 0.75f, height * 0.6f, Color.Blend(LandColors.Grass, LandColors.DryGrass, random.NextFloat(0f, 0.6f)), random);
            }
            else
            {
                PlantShapes.AddPine(shape, height, height * 0.42f, Color.Blend(new Color(0.21f, 0.4f, 0.25f), new Color(0.34f, 0.5f, 0.27f), random.NextFloat()), random);
            }
        }

        shape.Place = Matrix4x4.Identity;
    }

    /// <summary>Logs that swim down the river, one behind the other.</summary>
    private static IReadOnlyList<FloatingPlan> CreateLogs(River river, RandomNumbers random)
    {
        List<FloatingPlan> logs = [];

        foreach ((float along, float right) in (ReadOnlySpan<(float, float)>)[(-34f, 0.3f), (-15f, -0.4f), (-6f, 0.2f), (2.6f, 0.3f), (14f, 0.2f)])
        {
            RiverPlace middle = river.GetPlace(FallDistance + along);
            Vector2 place = FindBeside(middle, right);
            float degrees = float.RadiansToDegrees(MathF.Atan2(-middle.Direction.Y, middle.Direction.X)) + random.NextFloat(-40f, 40f);
            logs.Add(FloatingShapes.CreateLog(random.NextFloat(1.2f, 1.9f), random.NextFloat(0.11f, 0.16f), random) with
            {
                Start = new Vector3(place.X, middle.Position.Y, place.Y), Degrees = degrees,
            });
        }

        return logs;
    }

    private static Vector2 FindBeside(RiverPlace middle, float right)
    {
        return new Vector2(middle.Position.X, middle.Position.Z) + (new Vector2(-middle.Direction.Y, middle.Direction.X) * right);
    }

    private static void PutAt(ShapeBuilder shape, Vector2 place, float height, RandomNumbers random)
    {
        shape.Place = Matrix4x4.CreateRotationY(random.NextFloat(0f, MathF.Tau)) * Matrix4x4.CreateTranslation(place.X, height, place.Y);
    }

    private static bool IsNearRiver(SolidTriangle triangle)
    {
        return IsNear(triangle.First) || IsNear(triangle.Second) || IsNear(triangle.Third);

        static bool IsNear(Vector3 corner)
        {
            (_, float aside, float halfWidth) = FindNearest(new Vector2(corner.X, corner.Z));
            return aside - halfWidth < GroundBesideRiver;
        }
    }

    private static IEnumerable<SolidTriangle> FindTriangles(MeshData mesh)
    {
        MeshVertex[] vertices = mesh.Vertices.ToArray();
        int[] corners = mesh.Indices.ToArray();

        for (int corner = 0; corner < corners.Length; corner += 3)
        {
            yield return new SolidTriangle(vertices[corners[corner]].Position, vertices[corners[corner + 1]].Position, vertices[corners[corner + 2]].Position);
        }
    }
}
