// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Games.ActionRoguelite.Figures.Files;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Figures;

/// <summary>
/// The pictures of one part from several sides. A part can be turned in any way, so the nearest picture is chosen and then turned like a sheet of paper.
/// </summary>
internal sealed class PartViews
{
    /// <summary>A picture that would only be a tiny bit nearer does not replace the unmirrored one, so that nothing flickers between both.</summary>
    private const float SmallPreference = 0.0001f;

    private readonly View[] views;
    private readonly bool isUneven;

    /// <param name="picture">What the file says.</param>
    /// <param name="name">The name of the part.</param>
    /// <param name="fileName">The file, for messages.</param>
    /// <exception cref="Core.ShvlchckException">Thrown when a list does not have as many numbers as it needs.</exception>
    public PartViews(PartPicture picture, string name, string fileName)
    {
        if (picture.Sides.Count == 0)
        {
            throw FigureMistake.In(fileName, $"The picture '{name}' has no sides.");
        }

        Middle = FigureSpace.ReadPlace(picture.Middle, fileName, name);
        isUneven = picture.IsUneven == true;
        views = [.. picture.Sides.Select(side => CreateView(side, name, fileName))];
    }

    /// <summary>The middle of the part, seen from where it hangs.</summary>
    public Vector3 Middle { get; }

    /// <summary>Gives the directions of a picture that is drawn from a side.</summary>
    /// <param name="around">Around the part, in degrees: 0 is its front, and 90 its right side.</param>
    /// <param name="above">How far from above, in degrees.</param>
    public static ViewDirections GetDirections(float around, float above)
    {
        (float aroundSine, float aroundCosine) = MathF.SinCos(float.DegreesToRadians(around));
        (float aboveSine, float aboveCosine) = MathF.SinCos(float.DegreesToRadians(above));
        Vector3 level = new(aroundCosine, 0f, aroundSine);
        return new ViewDirections(
            (level * aboveCosine) + (Vector3.UnitY * aboveSine),
            new Vector3(aroundSine, 0f, -aroundCosine),
            (Vector3.UnitY * aboveCosine) - (level * aboveSine));
    }

    /// <summary>Finds the picture that shows a part best.</summary>
    /// <param name="seen">From where the viewer sees the part, in the directions of the part itself.</param>
    /// <param name="isMirrored">Whether the part is the mirrored one, such as a left arm.</param>
    public ChosenView Choose(in ViewDirections seen, bool isMirrored)
    {
        int best = 0;
        bool isBestFlipped = isMirrored;
        float nearest = float.MinValue;

        for (int index = 0; index < views.Length; index++)
        {
            for (int side = 0; side < 2; side++)
            {
                bool isFlipped = side == 1;

                if (isUneven && isFlipped != isMirrored)
                {
                    continue;
                }

                float near = Vector3.Dot(GetToward(index, isFlipped), seen.Toward) + (isFlipped == isMirrored ? SmallPreference : 0f);

                if (near > nearest)
                {
                    (best, isBestFlipped, nearest) = (index, isFlipped, near);
                }
            }
        }

        View view = views[best];
        ViewDirections own = isBestFlipped ? view.Directions.Mirror() : view.Directions;
        float turn = MathF.Atan2(
            Vector3.Dot(own.Right, seen.Up) - Vector3.Dot(own.Up, seen.Right),
            Vector3.Dot(own.Right, seen.Right) + Vector3.Dot(own.Up, seen.Up));
        return new ChosenView(view.Inside, view.Line, isBestFlipped, turn, own.Up.Y);
    }

    private Vector3 GetToward(int index, bool isFlipped)
    {
        Vector3 toward = views[index].Directions.Toward;
        return isFlipped ? toward with { Z = -toward.Z } : toward;
    }

    private static View CreateView(PartSide side, string name, string fileName)
    {
        if (side.From.Count != 2)
        {
            throw FigureMistake.In(fileName, $"A side of '{name}' needs two numbers in 'from'.");
        }

        return new View(GetDirections(side.From[0], side.From[1]), ReadArea(side.Inside, name, fileName), ReadArea(side.Line, name, fileName));
    }

    private static PartArea ReadArea(IReadOnlyList<float> numbers, string name, string fileName)
    {
        return numbers.Count == 6
            ? new PartArea(new PixelRegion((int)numbers[0], (int)numbers[1], (int)numbers[2], (int)numbers[3]), new Vector2(numbers[4], numbers[5]))
            : throw FigureMistake.In(fileName, $"A side of '{name}' needs six numbers each in 'inside' and 'line'.");
    }

    private readonly record struct View(ViewDirections Directions, PartArea Inside, PartArea Line);
}

/// <summary>From where something is seen. All three have a length of 1.</summary>
/// <param name="Toward">The way to the viewer.</param>
/// <param name="Right">The way to the right on the picture.</param>
/// <param name="Up">The way up on the picture.</param>
internal readonly record struct ViewDirections(Vector3 Toward, Vector3 Right, Vector3 Up)
{
    /// <summary>Gives the directions of the mirrored picture, which shows the mirrored thing.</summary>
    public ViewDirections Mirror()
    {
        return new ViewDirections(
            Toward with { Z = -Toward.Z }, new Vector3(-Right.X, -Right.Y, Right.Z), Up with { Z = -Up.Z });
    }

    /// <summary>Gives the same directions, seen by something that is turned.</summary>
    public ViewDirections SeenBy(Quaternion turned)
    {
        Quaternion back = Quaternion.Conjugate(turned);
        return new ViewDirections(Vector3.Transform(Toward, back), Vector3.Transform(Right, back), Vector3.Transform(Up, back));
    }

    /// <summary>Gives the same view, but further around something that stands upright.</summary>
    public ViewDirections TurnAround(float radians)
    {
        Quaternion turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -radians);
        return new ViewDirections(Vector3.Transform(Toward, turn), Vector3.Transform(Right, turn), Vector3.Transform(Up, turn));
    }
}

/// <summary>A piece of the picture with everything.</summary>
/// <param name="Region">Where it is.</param>
/// <param name="Hangs">The place on which the part hangs, from the left and top of it.</param>
internal readonly record struct PartArea(PixelRegion Region, Vector2 Hangs);

/// <summary>The picture that shows a part best.</summary>
/// <param name="Inside">The part.</param>
/// <param name="Line">Its dark shape, which is a little larger.</param>
/// <param name="IsFlipped">Whether the picture is mirrored.</param>
/// <param name="Turn">How far it is turned, in radians, counterclockwise.</param>
/// <param name="Height">How high something upright looks on it, as a part of its height.</param>
internal readonly record struct ChosenView(PartArea Inside, PartArea Line, bool IsFlipped, float Turn, float Height);
