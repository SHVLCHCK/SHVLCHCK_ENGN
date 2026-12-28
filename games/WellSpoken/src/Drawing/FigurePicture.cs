// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Showing;
using Shvlchck.Graphics;

namespace Shvlchck.Games.WellSpoken.Drawing;

/// <summary>
/// Draws one person out of their parts. Nothing is turned or scaled: when somebody leans, breathes or tilts their head, rows of pixels move
/// by whole pixels, each row a little more than the one below it.
/// </summary>
internal sealed class FigurePicture : IDisposable
{
    /// <summary>The numbers for a tilted head count this many pixels above the neck.</summary>
    private const float HeadHeight = 75f;

    private readonly FigureFile file;
    private readonly SpriteSheet sheet;

    /// <exception cref="ShvlchckException">Thrown when the picture is missing or a part is not on it.</exception>
    public FigurePicture(GameData data, FigureFile file, string fileName, GraphicsDevice graphics)
    {
        this.file = file;
        Image image = Image.Load(data, file.Picture);
        string[] mistakes = [.. FigureCheck.FindMistakes(file, image.Width, image.Height)];

        if (mistakes.Length > 0)
        {
            throw DataMistake.In(fileName, mistakes);
        }

        sheet = new SpriteSheet(graphics.CreateTexture(image, TextureFilter.Pixelated), pixelsPerUnit: 1f);
    }

    /// <summary>Frees the picture on the graphics card.</summary>
    public void Dispose()
    {
        sheet.Texture.Dispose();
    }

    /// <summary>Draws the person.</summary>
    /// <param name="frame">Where to draw.</param>
    /// <param name="person">How they move.</param>
    /// <param name="foot">Where the middle of their lower edge is, in pixels of the picture.</param>
    /// <param name="tint">The light on them.</param>
    /// <param name="blend">How far the picture is from the step before to the last one, from 0 to 1.</param>
    public void Draw(Frame frame, PersonMovement person, Vector2 foot, Color tint, float blend)
    {
        Posture posture = new(file, person, blend);

        for (int index = 0; index < file.Parts.Count; index++)
        {
            FigurePart part = file.Parts[index];
            FigureCell cell = part.Cell;
            int picture = part.Cells[person.Pictures.FindCombination(part)];
            Vector2 left = foot + new Vector2(part.Lefts[person.Pictures.GetStep(part.Values[0])], 0f);
            PixelRegion region = new(
                picture % cell.Columns * cell.Width, cell.FirstRow + (picture / cell.Columns * cell.Height), cell.Width, cell.Height);
            DrawPart(frame, posture, part, region, left, tint);
        }
    }

    /// <summary>Draws a part from its lowest row to its highest, and all rows that move alike at once.</summary>
    private void DrawPart(Frame frame, in Posture posture, FigurePart part, PixelRegion region, Vector2 left, Color tint)
    {
        int lowest = part.Top - region.Height;
        int first = lowest;
        PixelMove move = posture.FindMove(part.Follows, lowest);
        int upBelow = move.Up;

        for (int row = lowest + 1; row <= part.Top; row++)
        {
            PixelMove next = row == part.Top ? default : posture.FindMove(part.Follows, row);

            if (row < part.Top && next == move)
            {
                continue;
            }

            // Where the rows above go up more than those below, the lowest row of them is drawn again to fill the gap.
            int from = Math.Max(lowest, first - Math.Max(0, move.Up - upBelow));
            DrawRows(frame, part, region, left + new Vector2(move.Right, move.Up), from, row, tint);
            upBelow = move.Up;
            first = row;
            move = next;
        }
    }

    private void DrawRows(Frame frame, FigurePart part, PixelRegion region, Vector2 place, int from, int to, Color tint)
    {
        PixelRegion rows = region with { Y = region.Y + part.Top - to, Height = to - from };
        frame.Draw(new Sprite(sheet)
        {
            Region = rows,
            Position = new Vector3(place.X + (rows.Width / 2f), place.Y + ((from + to) / 2f), 0f),
            Tint = tint,
            Layer = DrawLayers.People,
        });
    }

    /// <summary>How far a row of pixels moves.</summary>
    private readonly record struct PixelMove(int Right, int Up);

    /// <summary>How somebody holds themselves in one picture, in pixels.</summary>
    private readonly struct Posture
    {
        private readonly FigureFile file;
        private readonly float lean;
        private readonly float shoulders;
        private readonly int walkingLift;
        private readonly int headRight;
        private readonly int headUp;
        private readonly float headTilt;
        private readonly int faceUp;
        private readonly int browsUp;

        public Posture(FigureFile file, PersonMovement person, float blend)
        {
            this.file = file;
            lean = person.GetLean(blend);
            shoulders = person.GetShoulders(blend);
            walkingLift = Round(person.GetWalkingLift(blend));
            headRight = Round(lean + person.HeadForward.Get(blend));
            headUp = Round(shoulders) + walkingLift;
            headTilt = person.HeadTilt.Get(blend);
            faceUp = Round(person.Chin.Get(blend) + person.GetNod(blend));
            browsUp = faceUp + Round(person.BrowLift.Get(blend));
        }

        /// <summary>Finds how far a row moves that is this high above the lower edge of the person.</summary>
        public PixelMove FindMove(FigureAnchor follows, int row)
        {
            if (follows == FigureAnchor.Body)
            {
                float share = Math.Clamp((row - file.HipsY) / (float)(file.ShouldersY - file.HipsY), 0f, 1f);
                return new PixelMove(Round(lean * share), Round(shoulders * share) + walkingLift);
            }

            int up = follows switch
            {
                FigureAnchor.Face => faceUp,
                FigureAnchor.Brows => browsUp,
                _ => 0,
            };
            float height = MathF.Max(0f, row + up - file.NeckY) / HeadHeight;
            return new PixelMove(headRight + Round(headTilt * height), headUp + up);
        }

        private static int Round(float pixels)
        {
            return (int)MathF.Floor(pixels + 0.5f);
        }
    }
}
