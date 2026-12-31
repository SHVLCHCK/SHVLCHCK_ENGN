// 261230_code
// 261230_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>The place of one item in the drawing order. A smaller key is drawn earlier.</summary>
/// <param name="Key">
/// The order. From the highest bits down: the layer, then solid before see-through, then what is behind the surface of water, the water and
/// what is in front of it, then the farthest first and what bends the picture last.
/// </param>
/// <param name="ItemIndex">The item's place in the draw list.</param>
internal readonly record struct SortEntry(ulong Key, int ItemIndex)
{
    private const int LayerShift = 32;
    private const ulong SeeThroughBit = 1UL << 31;
    private const uint SignBit = 1U << 31;

    /// <summary>
    /// Set for water and for what covers it. In a perspective view no distance is below 0, so the farthest-first number never has this bit
    /// itself.
    /// </summary>
    private const ulong AfterWaterBit = 1UL << 30;
    private const uint DistanceMask = SignBit - 1;

    /// <summary>Solid things of a layer come first, in any order, because the depth buffer sorts them out.</summary>
    public static ulong CreateSolidKey(int layer)
    {
        return GetLayerBits(layer);
    }

    /// <summary>What lies on the ground below everybody comes right after the solid things of its layer, in the order in which it was drawn.</summary>
    public static ulong CreateLowestKey(int layer)
    {
        return GetLayerBits(layer) | SeeThroughBit;
    }

    /// <summary>See-through things come after the solid ones of their layer, from back to front.</summary>
    public static ulong CreateSeeThroughKey(int layer, float distance)
    {
        uint farthestFirst = DistanceMask - (GetOrderedBits(distance) >> 1);
        return GetLayerBits(layer) | SeeThroughBit | farthestFirst;
    }

    /// <summary>Water comes after the see-through things behind its surface, which one sees through it.</summary>
    public static ulong CreateWaterKey(int layer)
    {
        return GetLayerBits(layer) | SeeThroughBit | AfterWaterBit;
    }

    /// <summary>In a perspective view, see-through things in front of water come after it, from back to front.</summary>
    public static ulong CreateKeyAfterWater(int layer, float distance)
    {
        return CreateSeeThroughKey(layer, distance) | AfterWaterBit;
    }

    /// <summary>What falls from the sky is everywhere, so it comes after the other see-through things and before what bends the picture.</summary>
    public static ulong CreateFallingKey(int layer)
    {
        return GetLayerBits(layer) | SeeThroughBit | (DistanceMask - 1);
    }

    /// <summary>What bends the picture comes after everything else on its layer.</summary>
    public static ulong CreateBendKey(int layer)
    {
        return GetLayerBits(layer) | SeeThroughBit | DistanceMask;
    }

    private static ulong GetLayerBits(int layer)
    {
        // Flipping the sign puts the negative layers below the positive ones.
        return (ulong)((uint)layer ^ SignBit) << LayerShift;
    }

    /// <summary>Turns a number into bits that have the same order as the numbers, also for negative numbers.</summary>
    private static uint GetOrderedBits(float value)
    {
        uint bits = BitConverter.SingleToUInt32Bits(value);
        return value < 0f ? ~bits : bits | SignBit;
    }
}
