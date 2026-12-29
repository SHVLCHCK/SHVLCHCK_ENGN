// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Puts blades of grass on the ground, evenly but without rows. The same plan always gives the same blades.</summary>
internal static class GrassScatterer
{
    /// <summary>About how many blades are drawn or left out together.</summary>
    private const float BladesInGroup = 600f;

    /// <summary>Steps of a row of places that never come close to each other. They are the powers of one over 1.3247, which solves x³ = x + 1.</summary>
    private const double FirstStep = 0.7548776662466927;
    private const double SecondStep = 0.5698402909980532;

    /// <summary>The most places at which a plan with bare places is asked whether grass grows there.</summary>
    private const long MostTries = GrassField.MostBlades * 10L;

    private const int StartRow = 11;
    private const int AmountRow = 12;
    private const int OrderRow = 13;
    private const int LeanRow = 14;

    /// <exception cref="ArgumentException">Thrown when there would be too many blades.</exception>
    public static (GrassBlade[] Blades, CopyGroup[] Groups) Scatter(MeshData ground, GrassPlan plan)
    {
        List<GrassBlade> blades = PutOnGround(ground, plan);
        return PutIntoGroups(blades, plan);
    }

    private static List<GrassBlade> PutOnGround(MeshData ground, GrassPlan plan)
    {
        ReadOnlySpan<MeshVertex> vertices = ground.Vertices;
        ReadOnlySpan<int> indices = ground.Indices;
        Vector3[] normals = MeshNormals.Find(ground);
        float leastUp = MathF.Cos(float.DegreesToRadians(plan.SteepestDegrees));
        List<GrassBlade> blades = [];
        double wanted = 0.0;
        long tried = 0;

        for (int corner = 0; corner < indices.Length; corner += 3)
        {
            (int first, int second, int third) = (indices[corner], indices[corner + 1], indices[corner + 2]);
            Vector3 start = vertices[first].Position;
            Vector3 toSecond = vertices[second].Position - start;
            Vector3 toThird = vertices[third].Position - start;
            Vector3 across = Vector3.Cross(toSecond, toThird);
            float doubleArea = across.Length();

            if (doubleArea <= 0f || across.Y < leastUp * doubleArea)
            {
                continue;
            }

            // What is left of a small triangle counts for the next one.
            wanted += doubleArea / 2.0 * plan.BladesPerUnit;

            // Without bare places, this is known before any work. With them, only a hopeless number stops here.
            if (wanted > (plan.FindAmount is null ? GrassField.MostBlades : MostTries))
            {
                throw CreateTooMany(nameof(plan));
            }

            for (; tried < (long)wanted; tried++)
            {
                (float alongSecond, float alongThird) = FindPlaceOnTriangle(plan.Chance, tried);
                Vector3 position = start + (toSecond * alongSecond) + (toThird * alongThird);

                if (plan.FindAmount is not null && plan.FindAmount(position) <= SteadyNoise.FindNumber(AmountRow, MixIn(plan.Chance, tried)))
                {
                    continue;
                }

                if (blades.Count == GrassField.MostBlades)
                {
                    throw CreateTooMany(nameof(plan));
                }

                Vector3 normal = Vector3.Normalize(
                    (normals[first] * (1f - alongSecond - alongThird)) + (normals[second] * alongSecond) + (normals[third] * alongThird));
                blades.Add(CreateBlade(position, normal, MixIn(plan.Chance, tried)));
            }
        }

        return blades;
    }

    private static ArgumentException CreateTooMany(string name)
    {
        return new ArgumentException(
            $"This ground would get more than {GrassField.MostBlades} blades of grass. Lower BladesPerUnit, or split the ground up.", name);
    }

    private static (float AlongSecond, float AlongThird) FindPlaceOnTriangle(int chance, long index)
    {
        double first = (SteadyNoise.FindNumber(StartRow, chance) + (index * FirstStep)) % 1.0;
        double second = (SteadyNoise.FindNumber(StartRow + 100, chance) + (index * SecondStep)) % 1.0;

        // The other half of the square is folded back onto the triangle.
        return first + second > 1.0 ? ((float)(1.0 - first), (float)(1.0 - second)) : ((float)first, (float)second);
    }

    private static GrassBlade CreateBlade(Vector3 position, Vector3 normal, long number)
    {
        return new GrassBlade
        {
            Position = position,
            Chances = new PackedColor(
                ToByte(SteadyNoise.FindNumber(LeanRow, number)),
                ToByte(SteadyNoise.FindNumber(LeanRow + 1, number)),
                ToByte(SteadyNoise.FindNumber(LeanRow + 2, number)),
                ToByte(SteadyNoise.FindNumber(LeanRow + 3, number))),
            GroundAndOrder = new PackedColor(
                ToByte((normal.X + 1f) / 2f), ToByte((normal.Y + 1f) / 2f), ToByte((normal.Z + 1f) / 2f), ToByte(SteadyNoise.FindNumber(OrderRow, number))),
        };
    }

    /// <summary>Sorts the blades into squares of the land. In each square, those that stay longest in the distance come first.</summary>
    private static (GrassBlade[] Blades, CopyGroup[] Groups) PutIntoGroups(List<GrassBlade> found, GrassPlan plan)
    {
        GrassBlade[] blades = [.. found];
        float squareSize = MathF.Sqrt(BladesInGroup / plan.BladesPerUnit);
        ulong[] keys = new ulong[blades.Length];

        for (int index = 0; index < blades.Length; index++)
        {
            keys[index] = FindSquareKey(blades[index].Position / squareSize) | blades[index].GroundAndOrder.Alpha;
        }

        // The numbers of the blades keep those with the same key in one order on every computer.
        int[] order = [.. Enumerable.Range(0, blades.Length)];
        Array.Sort(order, (one, other) => keys[one] != keys[other] ? keys[one].CompareTo(keys[other]) : one.CompareTo(other));
        GrassBlade[] sorted = new GrassBlade[blades.Length];
        List<CopyGroup> groups = [];
        int first = 0;

        for (int index = 0; index < order.Length; index++)
        {
            sorted[index] = blades[order[index]];
            bool isLastOfSquare = index + 1 == order.Length || keys[order[index]] >> 8 != keys[order[index + 1]] >> 8;

            if (isLastOfSquare)
            {
                Span<GrassBlade> group = sorted.AsSpan(first, index + 1 - first);
                CountTheOrder(group);
                groups.Add(CopyGroup.Around(group, first));
                first = index + 1;
            }
        }

        return (sorted, [.. groups]);
    }

    /// <summary>Changes the chance that sorted the blades into their exact place in the group, from 0 to 1.</summary>
    private static void CountTheOrder(Span<GrassBlade> group)
    {
        for (int index = 0; index < group.Length; index++)
        {
            group[index].GroundAndOrder = group[index].GroundAndOrder with { Alpha = (byte)(index * 256L / group.Length) };
        }
    }

    /// <summary>Gives every square of the land a number of its own, for up to a million squares to each side.</summary>
    private static ulong FindSquareKey(Vector3 square)
    {
        const long Middle = 1 << 20;
        ulong x = (ulong)((long)MathF.Floor(square.X) + Middle) & 0x1FFFFF;
        ulong z = (ulong)((long)MathF.Floor(square.Z) + Middle) & 0x1FFFFF;
        ulong y = (ulong)((long)MathF.Floor(square.Y) + 2048) & 0xFFF;
        return (((z << 21) | x) << 20) | (y << 8);
    }

    private static long MixIn(int chance, long index)
    {
        return ((long)chance << 32) ^ index;
    }

    private static byte ToByte(float value)
    {
        return (byte)((Math.Clamp(value, 0f, 1f) * 255f) + 0.5f);
    }
}
