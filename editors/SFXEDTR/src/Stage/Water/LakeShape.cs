// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Builds a lake between mountains, with rocks, a pier, a hut and trees. The water is at height 0.</summary>
internal static class LakeShape
{
    /// <summary>In how many directions from the middle the ground has corners.</summary>
    private const int Directions = 192;

    private const float UsualRadius = 18f;
    private const float PictureSize = 3f;

    /// <summary>The direction of the pier, in degrees around the middle. 0 is the front.</summary>
    private const float PierDegrees = 207f;
    private const float PierLength = 7.5f;
    private const float PierWidth = 1.5f;
    private const float PierHeight = 0.5f;
    private const float PierBeginsOnLand = 1.6f;
    private const float DistanceBetweenPosts = 1.7f;
    private const float PostRadius = 0.08f;
    private const float HutDegrees = 226f;
    private const float HutFromShore = 5f;

    private static readonly Color Sand = new(0.7f, 0.63f, 0.5f);
    private static readonly Color DeepGround = new(0.5f, 0.49f, 0.4f);
    private static readonly Color Pebbles = new(0.62f, 0.6f, 0.55f);
    private static readonly Color Grass = new(0.42f, 0.53f, 0.25f);
    private static readonly Color DryGrass = new(0.58f, 0.58f, 0.32f);
    private static readonly Color Rock = new(0.5f, 0.49f, 0.48f);
    private static readonly Color Snow = new(0.95f, 0.97f, 1f);
    private static readonly Color Wood = new(0.52f, 0.42f, 0.32f);
    private static readonly Color DarkWood = new(0.36f, 0.27f, 0.2f);
    private static readonly Color Roof = new(0.42f, 0.22f, 0.18f);
    private static readonly Color Reed = new(0.45f, 0.52f, 0.24f);

    /// <summary>Rocks that stand in the water: the direction, how far they are from the shore, and how wide and high above the water they are.</summary>
    private static readonly (float Degrees, float FromShore, float Width, float Above)[] RocksInWater =
    [
        (163f, 3.2f, 2.6f, 0.75f),
        (170f, 4.6f, 1.5f, 0.35f),
        (156f, 2.2f, 1.7f, 0.5f),
        (262f, 3f, 2.2f, 0.6f),
        (20f, 3.4f, 2.4f, 0.65f),
        (28f, 2.2f, 1.6f, 0.4f),
        (96f, 2.8f, 2f, 0.55f),
        (104f, 4.4f, 1.3f, 0.25f),
        (318f, 3f, 2.4f, 0.7f),
    ];

    /// <summary>How far from the middle the ground has corners, as parts of the way to the shore and then in units from the shore.</summary>
    private static readonly float[] PartsToShore =
        [0f, 0.12f, 0.24f, 0.36f, 0.46f, 0.55f, 0.62f, 0.68f, 0.73f, 0.77f, 0.81f, 0.845f, 0.875f, 0.9f, 0.925f, 0.945f, 0.96f, 0.975f, 0.988f, 1f];

    private static readonly float[] UnitsFromShore =
        [0.25f, 0.55f, 0.9f, 1.3f, 1.8f, 2.4f, 3.2f, 4.2f, 5.5f, 7f, 9f, 11.5f, 14.5f, 18f, 22f, 27f, 33f, 40f, 48f, 57f, 67f, 78f, 90f, 103f, 117f, 132f, 150f, 175f, 210f];

    public static WaterPlaceShape Create()
    {
        List<(Vector2 Middle, float Radius)> hindrances = [];
        return new WaterPlaceShape
        {
            Ground = CreateGround(),
            GroundPicture = SFXEDTR.GroundPicture.PaintPebbles(),
            Things = CreateThings(hindrances),
            Water = CreateWater(),
            IsWater = place => FindFromShore(place) < 0f && hindrances.TrueForAll(thing => Vector2.Distance(place, thing.Middle) > thing.Radius),
            Reach = new Vector2(UsualRadius * 1.25f),
        };
    }

    /// <summary>Gives the height of the ground at an X and Z.</summary>
    internal static float FindGround(Vector2 place)
    {
        const float Deepest = 4.6f;
        const float ShelfWidth = 12f;
        float land = FindFromShore(place);

        if (land < 0f)
        {
            float bumps = (HeightNoise.FindRough(place * 0.45f) - 0.5f) * 0.5f * HeightNoise.Smooth(-land / 4f);
            return (0.07f * land) - (Deepest * HeightNoise.Smooth(-land / ShelfWidth)) + bumps;
        }

        float hills = 1.7f * HeightNoise.Smooth(land / 16f) * (0.5f + HeightNoise.FindRough(place * 0.12f));
        float share = HeightNoise.Smooth((land - 16f) / 90f);

        // The sharp upper edges come from folding soft hills in the middle.
        float ridge = 1f - MathF.Abs((HeightNoise.Find((place * 0.024f) + new Vector2(4.2f, 9.1f)) * 2f) - 1f);
        float mountains = share * ((50f * ridge * ridge) + (13f * HeightNoise.FindRough(place * 0.055f)) - 6f);
        return (0.09f * MathF.Min(land, 20f)) + hills + MathF.Max(mountains, 0f);
    }

    /// <summary>Gives how far a place is from the shore: above 0 on land, and below 0 in the water.</summary>
    private static float FindFromShore(Vector2 place)
    {
        return place.Length() - FindShore(MathF.Atan2(place.X, place.Y));
    }

    private static float FindShore(float angle)
    {
        return UsualRadius
            + (1.9f * MathF.Sin((2f * angle) + 0.6f))
            + (1.2f * MathF.Sin((3f * angle) + 2.1f))
            + (0.5f * MathF.Sin((7f * angle) + 1.3f))
            + (0.2f * MathF.Sin((17f * angle) + 0.4f));
    }

    private static Vector2 FindDirection(float angle)
    {
        (float sine, float cosine) = MathF.SinCos(angle);
        return new Vector2(sine, cosine);
    }

    /// <summary>Gives the X and Z of a place that is some units from the shore, to the land or for less than 0 into the water.</summary>
    private static Vector2 FindPlace(float degrees, float fromShore)
    {
        float angle = float.DegreesToRadians(degrees);
        return FindDirection(angle) * (FindShore(angle) + fromShore);
    }

    private static MeshData CreateGround()
    {
        int rings = PartsToShore.Length + UnitsFromShore.Length;
        List<MeshVertex> vertices = [];

        for (int ring = 0; ring < rings; ring++)
        {
            for (int direction = 0; direction < Directions; direction++)
            {
                float angle = direction * MathF.Tau / Directions;
                float shore = FindShore(angle);
                float distance = ring < PartsToShore.Length ? shore * PartsToShore[ring] : shore + UnitsFromShore[ring - PartsToShore.Length];
                Vector2 place = FindDirection(angle) * distance;
                Vector3 position = new(place.X, FindGround(place), place.Y);
                vertices.Add(new MeshVertex(position, place / PictureSize, FindColor(place, position.Y)));
            }
        }

        return new MeshData([.. vertices], JoinRings(rings));
    }

    private static int[] JoinRings(int rings)
    {
        List<int> corners = [];

        for (int ring = 0; ring < rings - 1; ring++)
        {
            for (int direction = 0; direction < Directions; direction++)
            {
                int next = (direction + 1) % Directions;
                int inner = (ring * Directions) + direction;
                int innerNext = (ring * Directions) + next;
                corners.AddRange([inner, inner + Directions, innerNext + Directions]);

                // All corners of the first ring are in the middle.
                if (ring > 0)
                {
                    corners.AddRange([inner, innerNext + Directions, innerNext]);
                }
            }
        }

        return [.. corners];
    }

    private static Color FindColor(Vector2 place, float height)
    {
        const float Step = 0.4f;
        float chance = HeightNoise.FindRough(place * 0.4f);

        if (height < 0.12f)
        {
            return Color.Blend(Color.Blend(Pebbles, Sand, chance), DeepGround, HeightNoise.Smooth(-height / 2f));
        }

        Vector2 slope = new(
            FindGround(place + new Vector2(Step, 0f)) - height, FindGround(place + new Vector2(0f, Step)) - height);
        float steepness = slope.Length() / Step;
        Color green = Color.Blend(Grass, DryGrass, HeightNoise.Smooth((chance - 0.35f) * 2.5f));
        Color ground = Color.Blend(Color.Blend(Pebbles, Sand, chance), green, HeightNoise.Smooth((height - 0.12f) / 0.35f));
        Color withRock = Color.Blend(ground, Rock, HeightNoise.Smooth((steepness - 0.55f) * 3f + ((height - 14f) / 12f)));
        return Color.Blend(withRock, Snow, HeightNoise.Smooth((height + (chance * 8f) - (steepness * 3f) - 21f) / 5f));
    }

    private static MeshData CreateWater()
    {
        const float IntoShore = 1.2f;
        List<MeshVertex> vertices = [new MeshVertex(Vector3.Zero, Vector2.Zero, Color.White)];
        List<int> corners = [];

        for (int direction = 0; direction < Directions; direction++)
        {
            float angle = direction * MathF.Tau / Directions;
            Vector2 place = FindDirection(angle) * (FindShore(angle) + IntoShore);
            vertices.Add(new MeshVertex(new Vector3(place.X, 0f, place.Y), Vector2.Zero, Color.White));
            corners.AddRange([0, direction + 1, ((direction + 1) % Directions) + 1]);
        }

        return new MeshData([.. vertices], [.. corners]);
    }

    private static MeshData CreateThings(List<(Vector2 Middle, float Radius)> hindrances)
    {
        RandomNumbers random = new(seed: 88);
        ShapeBuilder shape = new();
        AddRocks(shape, hindrances, random);
        AddPier(shape, hindrances, random);
        AddHut(shape, random);
        AddTrees(shape, random);
        AddReeds(shape, random);
        return shape.CreateMesh();
    }

    private static void AddRocks(ShapeBuilder shape, List<(Vector2 Middle, float Radius)> hindrances, RandomNumbers random)
    {
        const float PartAtWater = 0.42f;

        foreach ((float degrees, float fromShore, float width, float above) in RocksInWater)
        {
            Vector2 place = FindPlace(degrees, -fromShore);
            float ground = FindGround(place);
            PutAt(shape, place, ground, random);
            PlantShapes.AddRock(shape, above - ground, width, FindGray(random), random);
            hindrances.Add((place, width * PartAtWater));
        }

        const int SmallRocks = 220;

        for (int rock = 0; rock < SmallRocks; rock++)
        {
            Vector2 place = FindPlace(random.NextFloat(0f, 360f), random.NextFloat(-5.5f, 1.8f));
            float width = random.NextFloat(0.2f, 0.75f);
            float ground = FindGround(place);

            // Small ones stay well below the water or on land, so that no ring has to go around them.
            if (ground is > -0.45f and < 0.05f || IsAtPier(place))
            {
                continue;
            }

            PutAt(shape, place, ground - (width * 0.1f), random);
            PlantShapes.AddRock(shape, width * 0.55f, width, FindGray(random), random);
        }

        shape.Place = Matrix4x4.Identity;
    }

    private static Color FindGray(RandomNumbers random)
    {
        return Color.Blend(new Color(0.46f, 0.45f, 0.44f), new Color(0.66f, 0.63f, 0.58f), random.NextFloat());
    }

    private static void PutAt(ShapeBuilder shape, Vector2 place, float height, RandomNumbers random)
    {
        shape.Place = Matrix4x4.CreateRotationY(random.NextFloat(0f, MathF.Tau)) * Matrix4x4.CreateTranslation(place.X, height, place.Y);
    }

    private static bool IsAtPier(Vector2 place)
    {
        Vector2 along = FindDirection(float.DegreesToRadians(PierDegrees));
        return Vector2.Dot(place, along) > 0f && MathF.Abs((place.X * along.Y) - (place.Y * along.X)) < PierWidth;
    }

    /// <summary>The pier goes from the shore toward the middle, on two rows of posts.</summary>
    private static void AddPier(ShapeBuilder shape, List<(Vector2 Middle, float Radius)> hindrances, RandomNumbers random)
    {
        const float BoardWidth = 0.26f;
        const float Gap = 0.025f;
        const float BoardThickness = 0.06f;
        float angle = float.DegreesToRadians(PierDegrees);
        float outerEnd = FindShore(angle) + PierBeginsOnLand;
        shape.Place = Matrix4x4.CreateRotationY(angle);

        for (float way = 0f; way < PierLength + PierBeginsOnLand; way += BoardWidth + Gap)
        {
            Color color = Color.Blend(Wood, DarkWood, random.NextFloat(0f, 0.55f));
            shape.AddBox(
                new Vector3(random.NextFloat(-0.02f, 0.02f), PierHeight - (BoardThickness / 2f), outerEnd - way), new Vector3(PierWidth, BoardThickness, BoardWidth), color);
        }

        foreach (float side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            float x = side * ((PierWidth / 2f) - 0.12f);
            float length = PierLength + PierBeginsOnLand;
            shape.AddBox(new Vector3(x, PierHeight - 0.13f, outerEnd - (length / 2f)), new Vector3(0.1f, 0.14f, length - 0.1f), DarkWood);

            for (float way = PierBeginsOnLand + 0.6f; way <= length; way += DistanceBetweenPosts)
            {
                Vector3 post = new(side * ((PierWidth / 2f) + 0.04f), 0f, outerEnd - way);
                Vector3 inWorld = Vector3.Transform(post, shape.Place);
                Vector2 place = new(inWorld.X, inWorld.Z);
                shape.AddBar(post with { Y = FindGround(place) - 0.3f }, post with { Y = PierHeight + 0.28f }, PostRadius, DarkWood, sides: 8);
                hindrances.Add((place, PostRadius));
            }
        }

        shape.Place = Matrix4x4.Identity;
    }

    /// <summary>A small hut of logs, whose door looks at the lake.</summary>
    private static void AddHut(ShapeBuilder shape, RandomNumbers random)
    {
        const float LogRadius = 0.13f;
        const float WallHeight = 2.2f;
        const float RidgeHeight = 3.7f;
        const float HalfWidth = 2.1f;
        const float HalfDepth = 1.6f;
        Vector2 place = FindPlace(HutDegrees, HutFromShore);

        // The front of the hut is at -Z, which this turns to the middle of the lake.
        shape.Place = Matrix4x4.CreateRotationY(float.DegreesToRadians(HutDegrees)) * Matrix4x4.CreateTranslation(place.X, FindGround(place) + 0.1f, place.Y);
        shape.AddBox(new Vector3(0f, -0.45f, 0f), new Vector3((HalfWidth * 2f) + 0.3f, 1f, (HalfDepth * 2f) + 0.3f), Rock);

        for (float height = LogRadius; height < WallHeight; height += LogRadius * 1.85f)
        {
            Color color = Color.Blend(Wood, DarkWood, random.NextFloat(0.2f, 0.7f));
            const float Beyond = 0.22f;
            shape.AddBar(new Vector3(-HalfWidth - Beyond, height, -HalfDepth), new Vector3(HalfWidth + Beyond, height, -HalfDepth), LogRadius, color);
            shape.AddBar(new Vector3(-HalfWidth - Beyond, height, HalfDepth), new Vector3(HalfWidth + Beyond, height, HalfDepth), LogRadius, color);
            shape.AddBar(new Vector3(-HalfWidth, height, -HalfDepth - Beyond), new Vector3(-HalfWidth, height, HalfDepth + Beyond), LogRadius, color);
            shape.AddBar(new Vector3(HalfWidth, height, -HalfDepth - Beyond), new Vector3(HalfWidth, height, HalfDepth + Beyond), LogRadius, color);
        }

        AddHutRoof(shape, WallHeight, RidgeHeight, HalfWidth, HalfDepth);
        const float Front = -HalfDepth - LogRadius;
        shape.AddBox(new Vector3(-0.7f, 0.95f, Front), new Vector3(0.95f, 1.9f, 0.08f), DarkWood);
        shape.AddBox(new Vector3(0.95f, 1.25f, Front), new Vector3(0.95f, 0.8f, 0.08f), Wood);
        shape.AddBox(new Vector3(0.95f, 1.25f, Front - 0.02f), new Vector3(0.78f, 0.64f, 0.08f), new Color(0.98f, 0.8f, 0.45f));
        shape.AddBox(new Vector3(0.95f, 1.25f, Front - 0.04f), new Vector3(0.05f, 0.64f, 0.08f), Wood);
        shape.AddBox(new Vector3(1.2f, 3.4f, 0.6f), new Vector3(0.5f, 1.7f, 0.5f), Rock);
        shape.Place = Matrix4x4.Identity;
    }

    private static void AddHutRoof(ShapeBuilder shape, float wallHeight, float ridgeHeight, float halfWidth, float halfDepth)
    {
        const float Overhang = 0.45f;
        const float Thickness = 0.14f;
        float drop = (ridgeHeight - wallHeight) / halfDepth * Overhang;

        foreach (float side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            Vector3 gable = new(side * halfWidth, wallHeight, 0f);
            Vector3 front = gable + new Vector3(0f, 0f, -side * halfDepth);
            Vector3 back = gable + new Vector3(0f, 0f, side * halfDepth);
            shape.AddTriangle(back, front, gable with { Y = ridgeHeight }, Wood);

            // Both ends of a slab have the same four corners.
            float outerZ = side * (halfDepth + Overhang);
            float outerY = wallHeight - drop;
            float x = halfWidth + Overhang;
            Vector3[] left =
            [
                new(-x, ridgeHeight, 0f), new(-x, outerY, outerZ), new(-x, outerY + Thickness, outerZ), new(-x, ridgeHeight + Thickness, 0f),
            ];
            Vector3[] right = [.. left.Select(corner => corner with { X = x })];

            if (side > 0f)
            {
                shape.AddTube(right, left, Roof, hasEnds: true);
            }
            else
            {
                shape.AddTube(left, right, Roof, hasEnds: true);
            }
        }
    }

    private static void AddTrees(ShapeBuilder shape, RandomNumbers random)
    {
        const int Trees = 190;
        Vector2 hut = FindPlace(HutDegrees, HutFromShore);

        for (int tree = 0; tree < Trees; tree++)
        {
            float share = random.NextFloat();
            Vector2 place = FindPlace(random.NextFloat(0f, 360f), 3.5f + (share * share * 62f));
            float height = random.NextFloat(5f, 11f);
            float ground = FindGround(place);
            bool isRound = random.NextBool(0.2f) && share < 0.5f;

            // The view from the hut to the lake stays open.
            if (Vector2.Distance(place, hut) < 5.5f || IsAtPier(place) || ground > 17f)
            {
                continue;
            }

            PutAt(shape, place, ground, random);

            if (isRound)
            {
                PlantShapes.AddRoundTree(shape, height * 0.75f, height * 0.6f, Color.Blend(Grass, DryGrass, random.NextFloat(0f, 0.6f)), random);
            }
            else
            {
                Color color = Color.Blend(new Color(0.21f, 0.4f, 0.25f), new Color(0.34f, 0.5f, 0.27f), random.NextFloat());
                PlantShapes.AddPine(shape, height, height * 0.42f, color, random);
            }
        }

        shape.Place = Matrix4x4.Identity;
    }

    /// <summary>Reeds stand together at a few places of the shore.</summary>
    private static void AddReeds(ShapeBuilder shape, RandomNumbers random)
    {
        const int BladesInGroup = 90;

        foreach (float middle in (ReadOnlySpan<float>)[188f, 246f, 292f, 338f, 52f, 128f])
        {
            for (int blade = 0; blade < BladesInGroup; blade++)
            {
                float aside = random.NextFloat(-1f, 1f) + random.NextFloat(-1f, 1f);
                Vector2 place = FindPlace(middle + (aside * 5f), -random.NextFloat(0.05f, 1.3f));
                AddReed(shape, new Vector3(place.X, FindGround(place) - 0.05f, place.Y), random);
            }
        }
    }

    private static void AddReed(ShapeBuilder shape, Vector3 root, RandomNumbers random)
    {
        const float HalfWidth = 0.022f;
        (float sine, float cosine) = MathF.SinCos(random.NextFloat(0f, MathF.Tau));
        Vector3 toSide = new(cosine * HalfWidth, 0f, sine * HalfWidth);
        Vector3 tip = root + new Vector3(random.NextFloat(-0.2f, 0.2f), random.NextFloat(0.9f, 1.7f), random.NextFloat(-0.2f, 0.2f));
        Color color = Color.Blend(Reed, DryGrass, random.NextFloat(0f, 0.8f));
        shape.AddTriangle(root - toSide, root + toSide, tip, color);
        shape.AddTriangle(root + toSide, root - toSide, tip, color);
    }
}
