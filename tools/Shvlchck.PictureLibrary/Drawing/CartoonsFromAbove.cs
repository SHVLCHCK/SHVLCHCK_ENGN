// 270101_code
// 270101_documentation
using Shvlchck.CartoonArt.Maps;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>Draws the cartoons for a map that is seen from above.</summary>
internal static class CartoonsFromAbove
{
    private const string GroundRole = "ground";
    private const string FrontRole = "wall-front";

    public static DrawnPicture DrawThings(GameData recipe, RecipePaths paths)
    {
        IReadOnlyDictionary<string, CartoonMapPicture> pictures = CartoonMapThings.Draw(recipe);
        (Image sheet, IReadOnlyList<ImageArea> areas) = Images.LaySmooth(
            [.. pictures.Values.Select(picture => picture.Image)], joinOthers: pictures.Count > 1);
        Dictionary<string, PicturePiece> pieces = pictures.Zip(areas).ToDictionary(pair => pair.First.Key, pair => Describe(pair.First.Value, pair.Second));
        return DrawnPicture.Create(
            sheet,
            paths.WritePieces(pieces, CartoonMapView.PixelsPerTile),
            PieceSizes.FindLargest(pieces.Values),
            PieceShow.Show(sheet, pieces, PictureKind.Thing, PictureView.FromAbove, CartoonMapView.PixelsPerTile));
    }

    public static DrawnPicture DrawGround(GameData recipe, RecipePaths paths)
    {
        IReadOnlyDictionary<string, Image> patterns = CartoonMapGround.Draw(recipe);
        (Image sheet, IReadOnlyList<ImageArea> areas) = Images.LaySmooth([.. patterns.Select(pattern => Images.SetApart(pattern.Value, CountPatterns(pattern.Key)))], joinOthers: true);
        Dictionary<string, PicturePiece> pieces = patterns.Keys.Zip(areas).ToDictionary(pair => pair.First, pair => DescribePattern(pair.First, pair.Second));
        PicturePiece ground = pieces[GroundRole];
        return DrawnPicture.Create(
            sheet,
            paths.WritePieces(pieces, CartoonMapView.PixelsPerTile),
            new PictureSize { Width = ground.Width, Height = ground.Height },
            PieceShow.Show(sheet, pieces, PictureKind.Ground, PictureView.FromAbove, CartoonMapView.PixelsPerTile));
    }

    private static PicturePiece Describe(CartoonMapPicture picture, ImageArea area)
    {
        return new PicturePiece
        {
            X = area.X,
            Y = area.Y,
            Width = area.Width,
            Height = area.Height,
            Below = picture.Below,
            TilesWide = picture.Thing.TilesWide,
            TilesDeep = picture.Thing.TilesDeep,
            IsFlat = picture.Thing.IsFlat,
        };
    }

    /// <summary>All but the usual ground are several patterns beside each other.</summary>
    private static int CountPatterns(string role)
    {
        return role switch
        {
            GroundRole => 1,
            FrontRole => CartoonMapGround.FrontPatterns,
            _ => Enum.GetValues<QuarterCase>().Length,
        };
    }

    private static PicturePiece DescribePattern(string role, ImageArea area)
    {
        int patterns = CountPatterns(role);
        bool hasSeveral = patterns > 1;
        return new PicturePiece
        {
            X = area.X,
            Y = area.Y,
            Width = (area.Width - ((patterns - 1) * Images.SmoothGap)) / patterns,
            Height = area.Height,
            Columns = hasSeveral ? patterns : null,
            Rows = hasSeveral ? 1 : null,
            Gap = hasSeveral ? Images.SmoothGap : null,
        };
    }
}
