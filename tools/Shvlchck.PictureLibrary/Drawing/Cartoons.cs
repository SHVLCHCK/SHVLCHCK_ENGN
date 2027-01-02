// 270101_code
// 270101_documentation
using Shvlchck.CartoonArt;
using Shvlchck.CartoonArt.Flat;
using Shvlchck.CartoonArt.Textures;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.JointedFigures;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>Draws the cartoon pictures.</summary>
internal static class Cartoons
{
    /// <summary>What a picture that is made by a method has in front of the name of that method.</summary>
    private const string NameStart = "cartoon-";

    private const string FigureFileName = "figure.json";
    private const string ThingsFileName = "things.json";

    public static DrawnPicture DrawFigure(GameData recipe, RecipePaths paths, IReadOnlyList<string> showsWith)
    {
        CartoonColorsFile colors = recipe.Read(CartoonColorsFile.FileName, CartoonColorsFile.Format);
        CartoonFigure figure = CartoonFigure.Load(recipe, FigureFileName, colors);
        CartoonSheet sheet = CartoonSheet.Draw(figure, paths.GetSheet());
        Image shown = Images.Trim(StandingFigure.Draw(figure.File, colors, showsWith));
        return DrawnPicture.Create(sheet.Picture, sheet.Describe(RecipePaths.JointedFigureSchema), DrawnPicture.GetSize(shown), shown);
    }

    public static DrawnPicture DrawThings(GameData recipe, RecipePaths paths)
    {
        IReadOnlyDictionary<string, Image> pictures = CartoonThings.Draw(recipe, ThingsFileName);

        if (pictures.Count == 1)
        {
            return DrawnPicture.Create(pictures.Values.Single());
        }

        (Image sheet, IReadOnlyList<ImageArea> areas) = Images.Lay([.. pictures.Values]);
        Dictionary<string, PicturePiece> pieces = pictures.Keys.Zip(areas).ToDictionary(
            pair => pair.First,
            pair => new PicturePiece { X = pair.Second.X, Y = pair.Second.Y, Width = pair.Second.Width, Height = pair.Second.Height });
        return DrawnPicture.Create(sheet, paths.WritePieces(pieces, pixelsPerTile: null), PieceSizes.FindLargest(pieces.Values), sheet);
    }

    public static DrawnPicture DrawSurface(GameData recipe)
    {
        return DrawnPicture.Create(SurfacePainter.DrawAll(recipe.Read(SurfacesFile.FileName, SurfacesFile.Format)).Values.Single());
    }

    public static DrawnPicture DrawByCode(string name)
    {
        string method = name.StartsWith(NameStart, StringComparison.Ordinal) ? name[NameStart.Length..] : name;
        return SceneryArt.Names.Contains(method)
            ? DrawnPicture.Create(SceneryArt.Draw(method))
            : throw new ShvlchckException(
                LibraryPictures.ErrorCode, $"No method draws '{name}'. There is one for {string.Join(", ", SceneryArt.Names.Select(known => NameStart + known))}.");
    }
}
