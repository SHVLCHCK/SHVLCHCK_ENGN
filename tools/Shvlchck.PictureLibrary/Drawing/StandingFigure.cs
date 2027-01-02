// 270101_code
// 270101_documentation
using Shvlchck.CartoonArt;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>Draws a whole cartoon figure as one picture. In a game, it is put together from many small ones.</summary>
internal static class StandingFigure
{
    private const string Name = "whole";
    private const string Ground = "ground";

    /// <summary>From where it is seen, in degrees from its front.</summary>
    private const float Around = 30f;

    /// <param name="file">The figure.</param>
    /// <param name="colors">Its colors.</param>
    /// <param name="wears">What is chosen among the parts that are not always there.</param>
    /// <exception cref="ShvlchckException">Thrown when the figure cannot wear something like that.</exception>
    public static Image Draw(CartoonFigureFile file, CartoonColorsFile colors, IReadOnlyList<string> wears)
    {
        if (wears.FirstOrDefault(word => file.Build.Parts.All(part => part.OnlyWith != word)) is string unknown)
        {
            throw new ShvlchckException(LibraryPictures.ErrorCode, $"'showsWith' on the card has '{unknown}', but no part of the figure has that in 'onlyWith'.");
        }

        Dictionary<string, CartoonPart> parts = [];

        foreach (JointedPart part in file.Build.Parts.Where(part => part.IsMirrored != true && (part.OnlyWith is null || wears.Contains(part.OnlyWith))))
        {
            IReadOnlyList<float> place = part is { Turned: not null, On: string joint } ? file.Build.Joints[joint].At : [0f, 0f, 0f];

            foreach (string name in file.Pictures[part.Picture].Parts)
            {
                parts[name] = Move(file.Parts[name], place);
            }
        }

        CartoonFigureFile whole = file with
        {
            Build = new JointedBuild
            {
                Joints = new Dictionary<string, JointEntry> { [Ground] = new() { At = [0f, 0f, 0f] } },
                Parts = [new JointedPart { Picture = Name, On = Ground }],
            },
            Pictures = new Dictionary<string, CartoonPieceEntry>
            {
                [Name] = new() { Parts = [.. parts.Keys], Around = [Around], Above = [file.DegreesFromAbove] },
            },
            Parts = parts,
        };
        return CartoonThings.Draw(CartoonFigure.Create(whole, colors, Name)).Values.Single();
    }

    /// <summary>Puts something that is described by itself, such as a tool, upright into the hand that holds it.</summary>
    private static CartoonPart Move(CartoonPart part, IReadOnlyList<float> way)
    {
        return part with
        {
            Balls = part.Balls?.Select(ball => ball with { At = Add(ball.At, way) }).ToArray(),
            Cuts = part.Cuts?.Select(ball => ball with { At = Add(ball.At, way) }).ToArray(),
            Boxes = part.Boxes?.Select(box => box with { At = Add(box.At, way) }).ToArray(),
            Sticks = part.Sticks?.Select(stick => stick with { Points = [.. stick.Points.Select(point => Add(point, way))] }).ToArray(),
        };
    }

    private static IReadOnlyList<float> Add(IReadOnlyList<float> place, IReadOnlyList<float> way)
    {
        return [.. place.Zip(way, (number, more) => number + more)];
    }
}
