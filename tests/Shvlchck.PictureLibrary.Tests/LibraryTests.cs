// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.PictureLibrary.Pages;
using Shvlchck.PixelArt.Files;
using Shvlchck.PixelArt.Side.Files;
using Shvlchck.CartoonArt;
using Shvlchck.CartoonArt.Maps;
using Shvlchck.CartoonArt.Textures;
using Shvlchck.Tests.Shared;

namespace Shvlchck.PictureLibrary.Tests;

public sealed class LibraryTests
{
    private const string Update = "Run: dotnet run -c Release --project editors/IMGEDTR/art -- .";

    /// <summary>Everybody can use the others. These belong to our stories.</summary>
    private static readonly string[] MainCharacters =
        ["cartoon-heroine", "cartoon-landlord", "heroine-from-above", "heroine-from-the-side", "heroine-in-battle", "honey-badger"];

    private static readonly string[] Ways = ["up", "right", "down", "left"];

    [Fact]
    public void EveryPictureHasACardAndEveryCardAPicture()
    {
        Assert.Empty(RealLibrary.Shelf.DescribeProblems());
        Assert.True(RealLibrary.Shelf.Pictures.Count >= 187, "A picture is gone from the library.");
    }

    [Fact]
    public void OnlyOurMainCharactersAreReserved()
    {
        IReadOnlyList<LibraryPicture> usual = RealLibrary.Shelf.Find(new PictureFilter());
        IReadOnlyList<LibraryPicture> reserved = RealLibrary.Shelf.Find(new PictureFilter { IsForReserved = true });

        // One of them in other colors is still the same character.
        Assert.Equal(MainCharacters, reserved.Where(picture => picture.Card.RecoloredFrom is null).Select(picture => picture.Name));
        Assert.All(reserved.Where(picture => picture.Card.RecoloredFrom is not null), picture => Assert.Contains(picture.Card.RecoloredFrom, MainCharacters));
        Assert.DoesNotContain(usual, picture => MainCharacters.Contains(picture.Name));
        Assert.Equal(RealLibrary.Shelf.Pictures.Count, usual.Count + reserved.Count);
    }

    /// <summary>A name tells at once what fits together, so it says the style or the view when it is not pixel art from above.</summary>
    [Fact]
    public void NamesOfCartoonsBeginLikeThat()
    {
        Assert.All(
            RealLibrary.Shelf.Pictures,
            picture => Assert.Equal(picture.Card.Style == PictureStyle.Cartoon, picture.Name.StartsWith("cartoon-", StringComparison.Ordinal)));
    }

    [Fact]
    public void EachPieceLiesInItsPictureAndHasARole()
    {
        int files = 0;

        foreach (LibraryPicture picture in RealLibrary.Shelf.Pictures.Where(HasPieces))
        {
            files++;
            PicturePiecesFile file = ReadPieces(picture);
            Image sheet = RealLibrary.LoadImage(Path.Combine(RealLibrary.Folder, file.Picture));
            Assert.All(file.Pieces, piece =>
            {
                Assert.Matches("^[a-zA-Z]+(-[a-zA-Z]+)*$", piece.Key);
                Assert.InRange(piece.Value.X + (piece.Value.Width * (piece.Value.Columns ?? 1)) + ((piece.Value.Gap ?? 0) * ((piece.Value.Columns ?? 1) - 1)), 1, sheet.Width);
                Assert.InRange(piece.Value.Y + (piece.Value.Height * (piece.Value.Rows ?? 1)), 1, sheet.Height);
            });
        }

        Assert.True(files > 0);
    }

    [Theory]
    [InlineData("wooden-fence", true)]
    [InlineData("low-wall", false)]
    [InlineData("hedge", false)]
    [InlineData("cartoon-wooden-fence", true)]
    [InlineData("cartoon-high-wall", true)]
    [InlineData("cartoon-low-wall", false)]
    [InlineData("cartoon-hedge", false)]
    public void AFenceHasAPieceForEveryWayAndSomeHaveAGate(string name, bool hasGate)
    {
        string[] gates = ["gate-shut", "gate-open", "gate-side-shut", "gate-side-open"];
        IEnumerable<string> roles = Enumerable.Range(1, (1 << Ways.Length) - 1)
            .Select(sides => string.Join('-', Ways.Where((_, index) => (sides & (1 << index)) != 0)))
            .Append("alone")
            .Concat(hasGate ? gates : []);

        PicturePiecesFile fence = ReadPieces(RealLibrary.Shelf.Pictures.Single(picture => picture.Name == name));

        Assert.Equal(roles.Order(StringComparer.Ordinal), fence.Pieces.Keys.Order(StringComparer.Ordinal));
    }

    /// <summary>Each picture is on it, so a new card without a new page fails here.</summary>
    [Fact]
    public void ThePageIsCurrent()
    {
        string saved = RealLibrary.ReadText(Path.Combine(RealLibrary.Engine, PicturePage.Path));
        string[] images = [.. Directory.GetFiles(Path.Combine(RealLibrary.Engine, PicturePage.ImageFolder)).Select(path => Path.GetFileNameWithoutExtension(path)!)];

        Assert.True(PicturePage.Write(RealLibrary.Shelf) == saved, $"{PicturePage.Path} is old. {Update}");
        Assert.Equal(RealLibrary.Shelf.Pictures.Select(picture => picture.Name), images.Order(StringComparer.Ordinal));
    }

    /// <summary>When a record of a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        const string Schemas = "editors/IMGEDTR/src/schemas";
        SavedSchema.AssertAreCurrent(
            (PictureCard.Format.CreateSchema(), $"{Schemas}/picture-card.schema.json"),
            (PixelArt.ColorsFile.Format.CreateSchema(), $"{Schemas}/from-above/colors.schema.json"),
            (PixelArt.Files.FigureFile.Format.CreateSchema(), $"{Schemas}/from-above/figure.schema.json"),
            (GroundsFile.Format.CreateSchema(), $"{Schemas}/from-above/grounds.schema.json"),
            (PixelArt.Files.MotionFile.Format.CreateSchema(), $"{Schemas}/from-above/motion.schema.json"),
            (PixelArt.Files.PuppetFile.Format.CreateSchema(), $"{Schemas}/from-above/puppet.schema.json"),
            (ThingsFile.Format.CreateSchema(), $"{Schemas}/from-above/things.schema.json"),
            (BackgroundFile.Format.CreateSchema(), $"{Schemas}/from-the-side/background.schema.json"),
            (PixelArt.ColorsFile.Format.CreateSchema(), $"{Schemas}/from-the-side/colors.schema.json"),
            (DecorationsFile.Format.CreateSchema(), $"{Schemas}/from-the-side/decorations.schema.json"),
            (PixelArt.Side.Files.FigureFile.Format.CreateSchema(), $"{Schemas}/from-the-side/figure.schema.json"),
            (PixelArt.Side.Files.MotionFile.Format.CreateSchema(), $"{Schemas}/from-the-side/motion.schema.json"),
            (PixelArt.Side.Files.PuppetFile.Format.CreateSchema(), $"{Schemas}/from-the-side/puppet.schema.json"),
            (TilesArtFile.Format.CreateSchema(), $"{Schemas}/from-the-side/tiles.schema.json"),
            (WorldColorsFile.Format.CreateSchema(), $"{Schemas}/from-the-side/world-colors.schema.json"),
            (CartoonColorsFile.Format.CreateSchema(), $"{Schemas}/cartoon/colors.schema.json"),
            (CartoonFigureFile.Format.CreateSchema(), $"{Schemas}/cartoon/figure.schema.json"),
            (CartoonMapGroundFile.Format.CreateSchema(), $"{Schemas}/cartoon/map-ground.schema.json"),
            (CartoonMapThingsFile.Format.CreateSchema(), $"{Schemas}/cartoon/map-things.schema.json"),
            (CartoonMotionsFile.Format.CreateSchema(), $"{Schemas}/cartoon/motions.schema.json"),
            (SurfacesFile.Format.CreateSchema(), $"{Schemas}/cartoon/surfaces.schema.json"));
    }

    private static bool HasPieces(LibraryPicture picture)
    {
        return picture.Card.Recipe is PictureRecipe.Things or PictureRecipe.Grounds or PictureRecipe.SideThings or PictureRecipe.SideGround
            or PictureRecipe.CartoonMapThings or PictureRecipe.CartoonMapGround
            || picture.Name is "cartoon-chest" or "cartoon-round-signs";
    }

    private static PicturePiecesFile ReadPieces(LibraryPicture picture)
    {
        using GameData data = GameData.OpenFolder(RealLibrary.Folder);
        return data.Read(LibraryPictures.GetPath(picture.Name, $"{picture.Name}.json"), PicturePiecesFile.Format);
    }
}
