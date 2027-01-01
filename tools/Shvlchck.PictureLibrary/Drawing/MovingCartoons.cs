// 270101_code
// 270101_documentation
using Shvlchck.CartoonArt;
using Shvlchck.CartoonArt.Maps;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PixelArt;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>Draws cartoons whose movements are one picture after the other, such as a bee that beats its wings.</summary>
internal static class MovingCartoons
{
    private const string ThingsFileName = "things.json";
    private const string MotionsFileName = "motions.json";

    /// <summary>Empty pixels around every frame, so that smooth drawing does not mix in the one beside it, also when it is drawn smaller.</summary>
    private const int Gap = 4;

    /// <summary>How many frames are beside each other.</summary>
    private const int Columns = 8;

    public static DrawnPicture Draw(GameData recipe, RecipePaths paths, string? shows)
    {
        CartoonColorsFile colors = recipe.Read(CartoonColorsFile.FileName, CartoonColorsFile.Format);
        CartoonMotions motions = new(CartoonFigure.Load(recipe, ThingsFileName, colors));
        (string Name, CartoonMotion Motion, IReadOnlyList<CartoonPicture> Pictures)[] drawn =
        [
            .. recipe.Read(MotionsFileName, CartoonMotionsFile.Format).Motions.Select(motion => (motion.Key, motion.Value, motions.Draw(motion.Key, motion.Value))),
        ];
        FrameSize frame = FindFrame([.. drawn.SelectMany(motion => motion.Pictures)]);
        CellCollector cells = new(frame, Columns);
        SheetMotion[] sheetMotions =
        [
            .. drawn.Select(motion => new SheetMotion(
                motion.Name, new CartoonTiming(motion.Motion), cells.Add(motion.Pictures.Select(picture => PutIntoFrame(picture, frame))))),
        ];
        MotionSheet sheet = new(cells.Join(), frame, sheetMotions);
        return MotionSheets.Create(new Dictionary<string, MotionSheet> { [DrawnPicture.First] = sheet }, paths, shows, CartoonMapView.PixelsPerTile);
    }

    /// <summary>Finds the smallest frame that holds every picture, and the place on which all of them hang.</summary>
    private static FrameSize FindFrame(IReadOnlyList<CartoonPicture> pictures)
    {
        int left = pictures.Max(picture => picture.HangsX) + Gap;
        int top = pictures.Max(picture => picture.HangsY) + Gap;
        int right = pictures.Max(picture => picture.Image.Width - picture.HangsX) + Gap;
        int below = Math.Max(0, pictures.Max(picture => picture.Image.Height - picture.HangsY) + Gap);
        return new FrameSize { Width = left + right, Height = top + below, FeetX = left, FeetY = top };
    }

    private static Image PutIntoFrame(CartoonPicture picture, FrameSize frame)
    {
        Image whole = new(frame.Width, frame.Height);
        Images.Cover(whole, picture.Image, frame.FeetX - picture.HangsX, frame.FeetY - picture.HangsY);
        return whole;
    }

    private sealed class CartoonTiming(CartoonMotion motion) : IMotionTiming
    {
        public int Frames => motion.Frames;

        public int? FramesPerSecond => motion.FramesPerSecond;

        public float? PixelsPerFrame => null;

        public float? PixelsPerSecond => null;

        public bool Repeats => motion.Repeats;

        public NextMotion? Next => null;

        public IReadOnlyList<Moment> Moments => [];
    }
}
