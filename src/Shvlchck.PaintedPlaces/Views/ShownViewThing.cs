// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.PaintedPlaces;

/// <summary>A thing that is put into a painting, whole or in pieces.</summary>
internal sealed class ShownViewThing
{
    private readonly PixelRegion[] frames;
    private readonly SpriteSheet sheet;
    private readonly BreakPattern pattern = new();
    private readonly Vector2[] chances = [];
    private readonly int number;

    /// <param name="thing">What the file says about it.</param>
    /// <param name="sheet">Its picture.</param>
    /// <param name="number">Its number in the file.</param>
    public ShownViewThing(ViewThing thing, SpriteSheet sheet, int number)
    {
        Thing = thing;
        this.sheet = sheet;
        this.number = number;
        frames = thing.Frames is null
            ? [new PixelRegion(0, 0, sheet.Texture.Width, sheet.Texture.Height)]
            : [.. thing.Frames.Select(part => part.Pixels)];
        Size = new Vector2(thing.Height * frames[0].Width / frames[0].Height, thing.Height);

        if (thing.Breaks is ViewBreaks breaks)
        {
            pattern.Break(breaks.Material, Size, hit: default, breaks.Seed ?? 0f, breaks.Pieces);
            RandomNumbers random = new(number + 1);
            chances = [.. Enumerable.Range(0, pattern.Count).Select(_ => new Vector2(random.NextFloat(), random.NextFloat()))];
        }
    }

    public ViewThing Thing { get; }

    public Vector2 Size { get; }

    /// <summary>Draws it.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="middle">Where its middle is now, before it floats.</param>
    /// <param name="layer">The draw layer.</param>
    /// <param name="seconds">How long the painting has been shown.</param>
    /// <param name="second">How much of the round is over.</param>
    /// <param name="isCalm">Whether the player wants calm pictures. Then it is whole and does not float.</param>
    public void Draw(Frame frame, Vector3 middle, int layer, double seconds, float second, bool isCalm)
    {
        float open = Thing.Opens is null ? 1f : ViewRound.FindShare(Thing.Opens, second);

        if (open <= 0f)
        {
            return;
        }

        float floating = isCalm ? 0f : ViewRound.FindFloating(Thing, seconds, number);
        Color tint = Thing.Tint ?? Color.White;

        // What has only one frame cannot open, so it gets visible softly.
        float presence = frames.Length == 1 ? open : 1f;
        Sprite sprite = new(sheet)
        {
            Region = frames[ViewRound.FindFrame(open, frames.Length)],
            Position = middle + new Vector3(0f, floating, 0f),
            Size = Size,
            Rotation = float.DegreesToRadians(Thing.Turn ?? 0f),
            Tint = tint with { Alpha = tint.Alpha * presence },
            Glow = new Glow(0f, Thing.Halo ?? 0f),
            Layer = layer,
        };
        float whole = Thing.Breaks is null || isCalm ? 1f : ViewRound.FindShare(Thing.Breaks.Whole, second);

        if (whole >= 1f)
        {
            frame.Draw(sprite);
        }
        else
        {
            DrawPieces(frame, sprite, Thing.Breaks!, whole, seconds);
        }
    }

    private void DrawPieces(Frame frame, in Sprite sprite, ViewBreaks breaks, float whole, double seconds)
    {
        for (int index = 0; index < pattern.Count; index++)
        {
            (Vector2 offset, float turn) = ViewRound.FindPiece(breaks, chances[index], pattern.GetCenter(index), Size.Y, whole, seconds);
            frame.Draw(
                new BrokenPiece(pattern, index)
                {
                    Center = sprite.Position,
                    Offset = new Vector3(offset, 0f),
                    Rotation = turn,
                    Looseness = Math.Clamp(offset.Length() / (Size.Y * 0.04f), 0f, 1f),
                    SideColor = breaks.SideColor,
                    SideHeat = breaks.SideHeat ?? 0f,
                },
                sprite);
        }
    }
}
