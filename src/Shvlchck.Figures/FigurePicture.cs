// 261230_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Figures;

/// <summary>
/// Draws one large person out of their parts. Nothing is turned or scaled: when somebody leans, breathes or tilts their head, rows of pixels
/// move by whole pixels, each row a little more than the one below it.
/// </summary>
/// <remarks>It stays ready until the game ends. Dispose it only when the game makes another one, such as after reading its data again.</remarks>
public sealed class FigurePicture : IDisposable
{
    /// <summary>How high a head is above the neck when the file does not say it.</summary>
    private const float UsualHeadHeight = 75f;

    private readonly FigureFile file;
    private readonly SpriteSheet sheet;

    /// <summary>Prepares a person whose picture the game made itself. Call this while the game loads.</summary>
    /// <param name="file">Where the parts are on the picture.</param>
    /// <param name="picture">The picture with all parts. The name of the picture in the file is not used.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ShvlchckException">Thrown when the file has a mistake or a part is not on the picture.</exception>
    public FigurePicture(FigureFile file, Image picture, GraphicsDevice graphics)
        : this(file, picture, graphics, "figure")
    {
    }

    private FigurePicture(FigureFile file, Image picture, GraphicsDevice graphics, string fileName)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(picture);
        ArgumentNullException.ThrowIfNull(graphics);
        FigureCheck.ThrowIfWrong(fileName, FigureCheck.FindMistakes(file));
        FigureCheck.ThrowIfWrong(fileName, FigureCheck.FindMistakes(file, picture.Width, picture.Height));
        this.file = file;
        sheet = new SpriteSheet(graphics.CreateTexture(picture, TextureFilter.Pixelated), pixelsPerUnit: 1f);
    }

    /// <summary>Reads the file of a person and its picture. Call this while the game loads.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="fileName">The file, such as <c>figures/heroine.json</c>.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <returns>The person, ready to be drawn.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or damaged, or when a part is not on the picture.</exception>
    public static FigurePicture Load(GameData data, string fileName, GraphicsDevice graphics)
    {
        return data.ReadChecked(() =>
        {
            FigureFile file = FigureFile.Load(data, fileName);
            return new FigurePicture(file, Image.Load(data, file.Picture), graphics, fileName);
        });
    }

    /// <summary>Frees the picture on the graphics card.</summary>
    public void Dispose()
    {
        sheet.Texture.Dispose();
    }

    /// <summary>Draws the person in the world. One pixel of their picture is one unit of the world, so the camera decides how large they are.</summary>
    /// <param name="frame">Where to draw.</param>
    /// <param name="movement">How they move.</param>
    /// <param name="foot">Where the middle of their lower edge is. Use whole numbers, so that their pixels fit to those of the world.</param>
    /// <param name="blend">How far the picture is from the step before to the last one, from 0 to 1. Usually it is <c>frame.Blend</c>.</param>
    /// <param name="tint">The light on them. White changes nothing.</param>
    /// <param name="layer">What covers what, as for a sprite.</param>
    public void Draw(Frame frame, FigureMovement movement, Vector2 foot, float blend, Color tint, int layer = 0)
    {
        Draw(new Target(frame, foot, Scale: null, tint, layer), movement, blend);
    }

    /// <summary>Draws the person on the screen, over everything in the world, such as while they talk in a game seen from above.</summary>
    /// <param name="frame">Where to draw.</param>
    /// <param name="movement">How they move.</param>
    /// <param name="foot">Where the middle of their lower edge is, in pixels from the top left corner of the screen.</param>
    /// <param name="scale">How many pixels of the screen one pixel of their picture is wide and high. Whole numbers look best.</param>
    /// <param name="blend">How far the picture is from the step before to the last one, from 0 to 1. Usually it is <c>frame.Blend</c>.</param>
    /// <param name="tint">The light on them. White changes nothing.</param>
    /// <param name="layer">What covers what, as for a sprite.</param>
    public void DrawOnScreen(Frame frame, FigureMovement movement, Vector2 foot, float scale, float blend, Color tint, int layer = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(scale);
        Draw(new Target(frame, foot, scale, tint, layer), movement, blend);
    }

    private void Draw(in Target target, FigureMovement movement, float blend)
    {
        ArgumentNullException.ThrowIfNull(target.Frame);
        ArgumentNullException.ThrowIfNull(movement);
        Posture posture = new(file, movement, blend);

        for (int index = 0; index < file.Parts.Count; index++)
        {
            FigurePart part = file.Parts[index];
            FigureCell cell = part.Cell;
            int picture = part.Cells[movement.Pictures.FindCombination(part)];
            float left = part.Lefts[movement.Pictures.GetStep(part.Values[0])];
            PixelRegion region = new(
                picture % cell.Columns * cell.Width, cell.FirstRow + (picture / cell.Columns * cell.Height), cell.Width, cell.Height);
            DrawPart(target, posture, part, region, left);
        }
    }

    /// <summary>Draws a part from its lowest row to its highest, and all rows that move alike at once.</summary>
    private void DrawPart(in Target target, in Posture posture, FigurePart part, PixelRegion region, float left)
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
            DrawRows(target, part, region, new Vector2(left + move.Right, move.Up), from, row);
            upBelow = move.Up;
            first = row;
            move = next;
        }
    }

    private void DrawRows(in Target target, FigurePart part, PixelRegion region, Vector2 place, int from, int to)
    {
        PixelRegion rows = region with { Y = region.Y + part.Top - to, Height = to - from };
        Vector2 middle = place + new Vector2(rows.Width / 2f, (from + to) / 2f);
        Sprite sprite = new(sheet) { Region = rows, Tint = target.Tint, Layer = target.Layer };

        if (target.Scale is float scale)
        {
            // On the screen, Y points down.
            Vector2 pixel = target.Foot + (new Vector2(middle.X, -middle.Y) * scale);
            target.Frame.DrawOnScreen(sprite with { Position = new Vector3(pixel, 0f), Size = new Vector2(rows.Width, rows.Height) * scale });
        }
        else
        {
            target.Frame.Draw(sprite with { Position = new Vector3(target.Foot + middle, 0f) });
        }
    }

    /// <summary>Where a person is drawn. Without a scale it is in the world, and with one on the screen.</summary>
    private readonly record struct Target(Frame Frame, Vector2 Foot, float? Scale, Color Tint, int Layer);

    /// <summary>How far a row of pixels moves.</summary>
    private readonly record struct PixelMove(int Right, int Up);

    /// <summary>How somebody holds themselves in one picture, in pixels.</summary>
    private readonly struct Posture
    {
        private readonly FigureFile file;
        private readonly float headHeight;
        private readonly float lean;
        private readonly float shoulders;
        private readonly int walkingLift;
        private readonly int headRight;
        private readonly int headUp;
        private readonly float headTilt;
        private readonly int faceUp;
        private readonly int browsUp;

        public Posture(FigureFile file, FigureMovement person, float blend)
        {
            this.file = file;
            headHeight = file.HeadHeight ?? UsualHeadHeight;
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
            float height = MathF.Max(0f, row + up - file.NeckY) / headHeight;
            return new PixelMove(headRight + Round(headTilt * height), headUp + up);
        }

        private static int Round(float pixels)
        {
            return (int)MathF.Floor(pixels + 0.5f);
        }
    }
}
