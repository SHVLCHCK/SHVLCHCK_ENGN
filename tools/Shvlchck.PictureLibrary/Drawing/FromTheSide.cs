// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PixelArt;
using Shvlchck.PixelArt.Side;
using Shvlchck.PixelArt.Side.Figures;
using Shvlchck.PixelArt.Side.Files;
using Shvlchck.PixelArt.Side.Scenery;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>Draws pixel art that is seen from the side.</summary>
internal static class FromTheSide
{
    private const int TileSize = GroundShape.TileSize;

    public static DrawnPicture DrawThings(GameData recipe, RecipePaths paths)
    {
        WorldColorsFile colors = recipe.Read(WorldColorsFile.FileName, WorldColorsFile.Format);
        DecorationsFile file = recipe.Read(DecorationsFile.FileName, DecorationsFile.Format);
        WorldArtCheck.ThrowIfWrong(colors, tiles: null, file, background: null);

        Shading shading = new(colors.Light);
        Image[] pictures = [.. file.Decorations.Values.Select(art => Paint(DecorationPicture.Draw(art, shading, file.Seed ?? 0), colors))];
        (Image sheet, IReadOnlyList<ImageArea> areas) = Images.Lay(pictures);
        Dictionary<string, PicturePiece> pieces = file.Decorations.Zip(areas).ToDictionary(
            pair => pair.First.Key, pair => Describe(pair.First.Value, pair.Second));
        return DrawnPicture.Create(sheet, paths.WritePieces(pieces, TileSize), PieceSizes.FindLargest(pieces.Values), sheet);
    }

    public static DrawnPicture DrawGround(GameData recipe, RecipePaths paths)
    {
        WorldColorsFile colors = recipe.Read(WorldColorsFile.FileName, WorldColorsFile.Format);
        TilesArtFile file = recipe.Read(TilesArtFile.FileName, TilesArtFile.Format);
        WorldArtCheck.ThrowIfWrong(colors, file, decorations: null, background: null);

        TileSheet sheet = TileSheet.Draw(file, new DecorationsFile { Decorations = new Dictionary<string, DecorationArt>() }, colors);
        Dictionary<string, PicturePiece> pieces = sheet.Materials
            .SelectMany(material => DescribePieces(material.Key, material.Value))
            .ToDictionary(piece => piece.Role, piece => Describe(piece.Piece));
        Image[] shown = [.. sheet.Materials.Values.Select(material => ShowBlock(sheet.Picture, material))];
        PictureSize size = new() { Width = TilesArtFile.PatternSize, Height = TilesArtFile.PatternSize };
        return DrawnPicture.Create(sheet.Picture, paths.WritePieces(pieces, TileSize), size, Images.Lay(shown).Sheet);
    }

    public static DrawnPicture DrawFigure(GameData recipe, RecipePaths paths, string? shows)
    {
        MotionSheet sheet = FigureSheet.DrawAll(recipe, isNarrow: true).Single().Sheet;
        return MotionSheets.Create(new Dictionary<string, MotionSheet> { [DrawnPicture.First] = sheet }, paths, shows);
    }

    public static DrawnPicture DrawPerson(GameData recipe, RecipePaths paths, string? shows)
    {
        return MotionSheets.Create(
            new Dictionary<string, MotionSheet> { [DrawnPicture.First] = PuppetSheet.Draw(recipe).Sheet }, paths, shows);
    }

    public static DrawnPicture DrawFarAway(GameData recipe)
    {
        WorldColorsFile colors = recipe.Read(WorldColorsFile.FileName, WorldColorsFile.Format);
        BackgroundFile file = recipe.Read(BackgroundFile.FileName, BackgroundFile.Format);
        WorldArtCheck.ThrowIfWrong(colors, tiles: null, decorations: null, file);
        return DrawnPicture.Create(Paint(BackgroundPicture.Draw(file.Pictures.Values.Single(), new Shading(colors.Light)), colors));
    }

    private static Image Paint(InkPicture picture, WorldColorsFile colors)
    {
        Image image = new(picture.Width, picture.Height);
        picture.Paint(image, 0, 0, colors.Materials);
        return image;
    }

    private static PicturePiece Describe(DecorationArt art, ImageArea area)
    {
        TilePiece piece = TileSheet.Describe(art, area.X, area.Y);
        return new PicturePiece { X = area.X, Y = area.Y, Width = area.Width, Height = area.Height, Left = piece.Left, Top = piece.Top };
    }

    private static PicturePiece Describe(TilePiece piece)
    {
        return new PicturePiece
        {
            X = piece.X,
            Y = piece.Y,
            Width = piece.Width,
            Height = piece.Height,
            Columns = piece.Columns,
            Rows = piece.Rows,
            Left = piece.Left,
            Top = piece.Top,
        };
    }

    /// <summary>A role is the material, the shape or the edge, and the part of it, such as <c>ground-steepUpRight-top</c>.</summary>
    private static IEnumerable<(string Role, TilePiece Piece)> DescribePieces(string material, TileMaterialPieces pieces)
    {
        return
        [
            .. pieces.Bodies.Select(body => ($"{material}-{body.Key}", body.Value)),
            .. pieces.Tops.Select(top => ($"{material}-{top.Key}-top", top.Value)),
            .. pieces.Bottoms.Select(bottom => ($"{material}-{bottom.Key}-bottom", bottom.Value)),
            .. pieces.Edges.Select(edge => ($"{material}-{edge.Key}", edge.Value)),
        ];
    }

    /// <summary>Shows a wide block of one material with its upper edge.</summary>
    private static Image ShowBlock(Image sheet, TileMaterialPieces pieces)
    {
        TilePiece body = pieces.Bodies.Values.First();
        TilePiece? top = pieces.Tops.Values.FirstOrDefault();
        int roomAbove = (top?.Top ?? TileSize) - TileSize;
        Image block = new(body.Width * body.Columns, roomAbove + (2 * body.Height));
        Images.Cover(block, Images.Cut(sheet, new ImageArea(body.X, body.Y, block.Width, 2 * body.Height)), 0, roomAbove);

        if (top is not null)
        {
            Images.Cover(block, Images.Cut(sheet, new ImageArea(top.X, top.Y, top.Width * top.Columns, top.Height)), 0, 0);
        }

        return block;
    }
}
