// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Breaking;

/// <summary>One corner of a side while a mesh is being cut.</summary>
internal readonly record struct CutCorner(ExactPoint Position, Vector2 TextureCoordinates, Color Color, Vector3 Normal)
{
    /// <summary>Gives the corner between two others.</summary>
    /// <param name="from">The first one.</param>
    /// <param name="to">The second one.</param>
    /// <param name="share">0 for the first one and 1 for the second one.</param>
    public static CutCorner Between(in CutCorner from, in CutCorner to, double share)
    {
        float part = (float)share;

        return new CutCorner(
            from.Position + ((to.Position - from.Position) * share),
            Vector2.Lerp(from.TextureCoordinates, to.TextureCoordinates, part),
            new Color(
                float.Lerp(from.Color.Red, to.Color.Red, part),
                float.Lerp(from.Color.Green, to.Color.Green, part),
                float.Lerp(from.Color.Blue, to.Color.Blue, part),
                float.Lerp(from.Color.Alpha, to.Color.Alpha, part)),
            Vector3.Lerp(from.Normal, to.Normal, part));
    }
}
