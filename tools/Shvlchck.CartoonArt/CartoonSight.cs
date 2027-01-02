// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.JointedFigures;

namespace Shvlchck.CartoonArt;

/// <summary>From where something is seen.</summary>
/// <param name="From">The place that the picture is drawn around.</param>
/// <param name="Directions">The ways to the viewer, and to the right and up on the picture.</param>
/// <param name="TowardLight">The way to the light that decides which tone shows, with a length of 1.</param>
/// <param name="Ground">The ground at height 0, which hides what is below it, or null without one.</param>
internal sealed record CartoonSight(Vector3 From, ViewDirections Directions, Vector3 TowardLight, CartoonGround? Ground = null)
{
    /// <summary>The light for something that turns a lot: a little from above, and most of it from the viewer.</summary>
    private static readonly Vector2 LightFromFront = new(0.3f, 1f);

    /// <summary>Finds out how the viewer sees a piece of a figure. The piece hangs still on the standing figure, and the viewer walks around it.</summary>
    /// <param name="file">The figure, for its light.</param>
    /// <param name="piece">The piece.</param>
    /// <param name="around">From where it is seen, in degrees around it. 0 is its front.</param>
    /// <param name="above">How far from above, in degrees.</param>
    public static CartoonSight Find(CartoonFigureFile file, CartoonPiece piece, float around, float above)
    {
        ViewDirections own = JointedPictures.GetDirections(around, above);
        ViewDirections turned = new(
            Vector3.Transform(own.Toward, piece.Hangs.Turn), Vector3.Transform(own.Right, piece.Hangs.Turn), Vector3.Transform(own.Up, piece.Hangs.Turn));
        Vector2 light = piece.Entry.IsLitFromFront == true ? LightFromFront : new Vector2(file.Light.From[0], file.Light.From[1]);
        return new CartoonSight(piece.Hangs.Place, turned, Vector3.Normalize((turned.Up * light.X) + (turned.Toward * light.Y)));
    }
}

/// <summary>The ground below things, on which their shadows fall.</summary>
/// <param name="TowardSun">The way to the sun. It can be another one than the way to the light, because shadows look best beside a thing and not behind it.</param>
/// <param name="Shadow">The color of a shadow. It is a little see-through.</param>
internal sealed record CartoonGround(Vector3 TowardSun, Color Shadow);
