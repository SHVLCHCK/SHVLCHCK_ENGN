// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.CartoonArt;

/// <summary>Draws a cartoon thing picture by picture while parts of it swing.</summary>
/// <param name="figure">The thing. Its file has one picture, seen from one side.</param>
internal sealed class CartoonMotions(CartoonFigure figure)
{
    private readonly CartoonPiece whole = figure.Pieces.Count == 1
        ? figure.Pieces.Values.Single()
        : throw new ShvlchckException(CartoonFigure.ErrorCode, "A cartoon that moves needs exactly one picture in 'pictures'.");

    /// <summary>Draws every picture of a movement. All of them hang on the same place.</summary>
    /// <param name="name">The name of the movement, for messages.</param>
    /// <param name="motion">The movement.</param>
    /// <exception cref="ShvlchckException">Thrown when the movement has a mistake.</exception>
    public IReadOnlyList<CartoonPicture> Draw(string name, CartoonMotion motion)
    {
        Swing[] swings = [.. motion.Swings.Select(swing => ReadSwing(name, swing))];
        return [.. Enumerable.Range(0, motion.Frames).Select(frame => DrawAt(swings, (float)frame / motion.Frames))];
    }

    /// <param name="swings">What swings.</param>
    /// <param name="share">How much of the movement is over, from 0 to 1.</param>
    private CartoonPicture DrawAt(IReadOnlyList<Swing> swings, float share)
    {
        CartoonPiece moved = new([.. whole.Parts.Select(part => Move(part, swings, share))], whole.Hangs, whole.Entry, whole.OpenPlaces);
        CartoonDrawing drawing = moved.Draw(figure.File, whole.Entry.Around[0], whole.Entry.Above[0]);
        return drawing.Line.Cover(drawing.Inside);
    }

    private static SolidCartoonPart Move(SolidCartoonPart part, IReadOnlyList<Swing> swings, float share)
    {
        Matrix4x4 move = swings
            .Where(swing => swing.Parts is null || swing.Parts.Contains(part.Name))
            .Aggregate(Matrix4x4.Identity, (all, swing) => all * swing.FindMove(share));
        return move.IsIdentity ? part : part.Move(move);
    }

    private Swing ReadSwing(string name, CartoonSwing swing)
    {
        if (swing.Parts?.FirstOrDefault(part => whole.Parts.All(known => known.Name != part)) is string unknown)
        {
            throw new ShvlchckException(
                CartoonFigure.ErrorCode,
                $"The movement '{name}' moves the part '{unknown}', which is not in the picture. The parts are "
                    + $"{string.Join(", ", whole.Parts.Select(part => part.Name).Distinct())}.");
        }

        return new Swing(swing.Parts, swing.Times, ReadNumbers(name, swing.Around), ReadNumbers(name, swing.Turned), ReadNumbers(name, swing.Moved));
    }

    private static Vector3 ReadNumbers(string name, IReadOnlyList<float>? numbers)
    {
        return numbers switch
        {
            null => Vector3.Zero,
            [float forward, float up, float right] => new Vector3(forward, up, right),
            _ => throw new ShvlchckException(
                CartoonFigure.ErrorCode, $"In the movement '{name}', 'around', 'turned' and 'moved' need three numbers each."),
        };
    }

    private sealed record Swing(IReadOnlyList<string>? Parts, int Times, Vector3 Around, Vector3 Turned, Vector3 Moved)
    {
        public Matrix4x4 FindMove(float share)
        {
            // It slows down at both ends, like a pendulum.
            float way = (1f - MathF.Cos(share * Times * MathF.Tau)) / 2f;
            return Matrix4x4.CreateTranslation(-Around)
                * Matrix4x4.CreateFromQuaternion(CartoonPartBuilder.Turn(Turned * way))
                * Matrix4x4.CreateTranslation(Around + (Moved * way));
        }
    }
}
