// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PixelArt;
using Shvlchck.PixelArt.Figures;
using Shvlchck.PixelArt.Files;
using Shvlchck.PixelArt.People;
using Shvlchck.PixelArt.Scenery;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>Draws pixel art that is seen from above.</summary>
internal static class FromAbove
{
    /// <summary>The sheet of a person that gets the name of the picture. Every other one has its own name after that.</summary>
    private const string MainSheet = "main";

    /// <summary>So much of each ground is shown where there is room for only one picture.</summary>
    private const int ShownGround = 64;

    private const int PixelsPerTile = 32;

    public static DrawnPicture DrawThings(GameData recipe, RecipePaths paths)
    {
        ColorsFile colors = recipe.Read(ColorsFile.FileName, ColorsFile.Format);
        ThingsFile file = recipe.Read(ThingsFile.FileName, ThingsFile.Format);
        WorldArtCheck.ThrowIfWrong(colors, grounds: null, file);

        Shading shading = new(colors.Light);
        Image[] pictures = [.. file.Things.Values.Select(art => Paint(ThingPicture.Draw(art, shading, file.Seed), colors))];
        (Image sheet, IReadOnlyList<ImageArea> areas) = Images.Lay(pictures);
        Dictionary<string, PicturePiece> pieces = file.Things.Zip(areas).ToDictionary(pair => pair.First.Key, pair => Describe(pair.First.Value, pair.Second));
        return DrawnPicture.Create(sheet, paths.WritePieces(pieces, PixelsPerTile), PieceSizes.FindLargest(pieces.Values), FenceYard.CanShow(pieces) ? FenceYard.Show(sheet, pieces) : sheet);
    }

    public static DrawnPicture DrawGrounds(GameData recipe, RecipePaths paths)
    {
        ColorsFile colors = recipe.Read(ColorsFile.FileName, ColorsFile.Format);
        GroundsFile file = recipe.Read(GroundsFile.FileName, GroundsFile.Format);
        WorldArtCheck.ThrowIfWrong(colors, file, things: null);

        GroundSheet sheet = GroundSheet.Draw(file, colors);
        PlacePieces place = sheet.Places.Values.Single();
        int cases = Enum.GetValues<TileMaps.QuarterCase>().Length;
        Dictionary<string, PicturePiece> pieces = new() { ["ground"] = Describe(place.Ground, GroundsFile.GroundSize, GroundsFile.GroundSize) };

        foreach ((string mark, LaidGroundPieces laid) in place.Marks)
        {
            pieces.Add(mark, Describe(laid.Place, GroundsFile.PatternSize, GroundsFile.PatternSize, cases, laid.Pictures));
        }

        pieces.Add("wall-top", Describe(place.WallTop, GroundsFile.PatternSize, GroundsFile.PatternSize, cases, rows: 1));
        pieces.Add("wall-front", Describe(place.WallFront, GroundsFile.PatternSize, WallMaterial.FrontHeight, columns: 2, rows: 1));

        Image[] shown =
        [
            .. pieces.Values.Select(piece => Images.Cut(
                sheet.Picture, new ImageArea(piece.X, piece.Y, Math.Min(ShownGround, piece.Width), Math.Min(ShownGround, piece.Height)))),
        ];
        PictureSize size = new() { Width = GroundsFile.GroundSize, Height = GroundsFile.GroundSize };
        return DrawnPicture.Create(sheet.Picture, paths.WritePieces(pieces, PixelsPerTile), size, Images.Lay(shown, width: 3 * (ShownGround + 4)).Sheet);
    }

    public static DrawnPicture DrawFigure(GameData recipe, RecipePaths paths, string? shows)
    {
        MotionSheet sheet = FigureSheets.Draw(recipe).Values.Single();
        return MotionSheets.Create(new Dictionary<string, MotionSheet> { [DrawnPicture.First] = sheet }, paths, shows);
    }

    public static DrawnPicture DrawPerson(GameData recipe, RecipePaths paths, string? shows)
    {
        return MotionSheets.Create(
            PersonSheets.Draw(recipe).Sheets.ToDictionary(pair => pair.Key == MainSheet ? DrawnPicture.First : $"-{pair.Key}", pair => pair.Value),
            paths,
            shows);
    }

    private static Image Paint(InkPicture picture, ColorsFile colors)
    {
        Image image = new(picture.Width, picture.Height);
        picture.Paint(image, 0, 0, colors.Materials);
        return image;
    }

    private static PicturePiece Describe(ThingArt art, ImageArea area)
    {
        return new PicturePiece
        {
            X = area.X,
            Y = area.Y,
            Width = area.Width,
            Height = area.Height,
            Below = art.Below,
            TilesWide = art.TilesWide,
            TilesDeep = art.TilesDeep,
            IsFlat = art.IsFlat,
        };
    }

    private static PicturePiece Describe(SheetPlace place, int width, int height, int? columns = null, int? rows = null)
    {
        return new PicturePiece { X = place.X, Y = place.Y, Width = width, Height = height, Columns = columns, Rows = rows };
    }
}
