// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.PictureLibrary.Drawing;

/// <summary>Draws the pictures of the library from their recipes.</summary>
internal static class RecipeDrawing
{
    /// <summary>Draws one picture.</summary>
    /// <param name="libraryFolder">The data folder with the library, such as <c>editors/IMGEDTR/src/data</c>.</param>
    /// <param name="picture">The picture.</param>
    /// <returns>What came out, or null for a picture without a recipe.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file of the recipe has a mistake.</exception>
    public static DrawnPicture? Draw(string libraryFolder, LibraryPicture picture)
    {
        if (picture.Card.Recipe is not PictureRecipe kind)
        {
            return null;
        }

        if (kind == PictureRecipe.Code)
        {
            return Cartoons.DrawByCode(picture.Name);
        }

        using GameData recipe = GameData.OpenFolder(
            Path.Combine(libraryFolder, LibraryPictures.GetPath(picture.Name, LibraryPictures.RecipeFolder)));
        return Draw(recipe, picture);
    }

    /// <summary>Draws one picture from files that are open already.</summary>
    /// <param name="recipe">The files of its recipe.</param>
    /// <param name="picture">The picture, which must have a recipe with files.</param>
    /// <returns>What came out.</returns>
    /// <exception cref="ShvlchckException">Thrown when a file of the recipe has a mistake.</exception>
    public static DrawnPicture Draw(GameData recipe, LibraryPicture picture)
    {
        RecipePaths paths = new(picture.Name);
        string? shows = picture.Card.Shows;

        return picture.Card.Recipe switch
        {
            PictureRecipe.Things => FromAbove.DrawThings(recipe, paths),
            PictureRecipe.Grounds => FromAbove.DrawGrounds(recipe, paths),
            PictureRecipe.Figure => FromAbove.DrawFigure(recipe, paths, shows),
            PictureRecipe.Person => FromAbove.DrawPerson(recipe, paths, shows),
            PictureRecipe.SideThings => FromTheSide.DrawThings(recipe, paths),
            PictureRecipe.SideGround => FromTheSide.DrawGround(recipe, paths),
            PictureRecipe.SideFigure => FromTheSide.DrawFigure(recipe, paths, shows),
            PictureRecipe.SidePerson => FromTheSide.DrawPerson(recipe, paths, shows),
            PictureRecipe.FarAway => FromTheSide.DrawFarAway(recipe),
            PictureRecipe.CartoonFigure => Cartoons.DrawFigure(recipe, paths, picture.Card.ShowsWith ?? []),
            PictureRecipe.CartoonThings => Cartoons.DrawThings(recipe, paths),
            PictureRecipe.CartoonMotions => MovingCartoons.Draw(recipe, paths, shows),
            PictureRecipe.CartoonSurface => Cartoons.DrawSurface(recipe),
            PictureRecipe.CartoonMapThings => CartoonsFromAbove.DrawThings(recipe, paths),
            PictureRecipe.CartoonMapGround => CartoonsFromAbove.DrawGround(recipe, paths),
            _ => throw new InvalidOperationException($"Nothing draws the recipe {picture.Card.Recipe}."),
        };
    }
}
