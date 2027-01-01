// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.MapViews;

/// <summary>What a map that is seen from above is drawn from, whether its numbers are in its <c>ground.json</c> or in files with pieces.</summary>
internal sealed record MapGroundParts
{
    private const string GroundRole = "ground";
    private const string WallTopRole = "wall-top";
    private const string WallFrontRole = "wall-front";

    public required string Picture { get; init; }

    public required int PixelsPerTile { get; init; }

    public required bool IsSmooth { get; init; }

    public required int GroundTiles { get; init; }

    public required int PatternTiles { get; init; }

    public required PatternPlace Ground { get; init; }

    public required PatternPlace WallTop { get; init; }

    public required PatternPlace WallFront { get; init; }

    public required IReadOnlyDictionary<string, PatternPlace> LaidGrounds { get; init; }

    /// <summary>Gets the things by their marks. Each has its picture.</summary>
    public required IReadOnlyDictionary<string, MapThing> Things { get; init; }

    public required IReadOnlyDictionary<string, MapFence> Fences { get; init; }

    /// <summary>Reads the file, and the files with pieces that it names.</summary>
    /// <exception cref="ShvlchckException">Thrown when one of them is missing or has a mistake.</exception>
    public static MapGroundParts Read(GameData data, string fileName)
    {
        MapGroundFile file = data.Read(fileName, MapGroundFile.Format);
        PieceFiles.CheckGround(
            fileName,
            file.GroundPieces is not null,
            ("groundPicture", file.GroundPicture),
            ("groundTiles", file.GroundTiles),
            ("patternTiles", file.PatternTiles),
            ("ground", file.Ground),
            ("wallTop", file.WallTop),
            ("wallFront", file.WallFront));

        PieceFiles pieceFiles = new(data, fileName, file.PixelsPerTile);
        Dictionary<string, MapThing> things = ReadThings(file, fileName);
        Dictionary<string, MapFence> fences = new(file.Fences ?? new Dictionary<string, MapFence>());

        foreach ((string mark, MapPiece piece) in file.Pieces ?? new Dictionary<string, MapPiece>())
        {
            AddPiece(mark, piece, pieceFiles, things, fences);
        }

        return file.GroundPieces is string groundPieces
            ? CreateFromPieces(pieceFiles.Read(groundPieces), groundPieces, things, fences) with { IsSmooth = file.IsSmooth ?? false }
            : new MapGroundParts
            {
                Picture = file.GroundPicture!,
                PixelsPerTile = file.PixelsPerTile,
                IsSmooth = file.IsSmooth ?? false,
                GroundTiles = file.GroundTiles!.Value,
                PatternTiles = file.PatternTiles!.Value,
                Ground = file.Ground!,
                WallTop = file.WallTop!,
                WallFront = file.WallFront!,
                LaidGrounds = file.LaidGrounds ?? new Dictionary<string, PatternPlace>(),
                Things = things,
                Fences = fences,
            };
    }

    private static Dictionary<string, MapThing> ReadThings(MapGroundFile file, string fileName)
    {
        Dictionary<string, MapThing> things = [];

        foreach ((string mark, MapThing thing) in file.Things ?? new Dictionary<string, MapThing>())
        {
            string picture = thing.Picture
                ?? file.ThingPicture
                ?? throw MapViewErrorCodes.CreateError(fileName, $"'things.{mark}' has no picture. Give it a 'picture', or add 'thingPicture' for all things.");
            things.Add(mark, thing with { Picture = picture });
        }

        return things;
    }

    private static MapGroundParts CreateFromPieces(
        PicturePiecesFile file, string fileName, IReadOnlyDictionary<string, MapThing> things, IReadOnlyDictionary<string, MapFence> fences)
    {
        int pixelsPerTile = file.PixelsPerTile!.Value;
        PicturePiece ground = file.GetPiece(fileName, GroundRole);
        PicturePiece wallTop = file.GetPiece(fileName, WallTopRole);
        string[] usual = [GroundRole, WallTopRole, WallFrontRole];

        return new MapGroundParts
        {
            Picture = file.Picture,
            PixelsPerTile = pixelsPerTile,
            IsSmooth = false,
            GroundTiles = ground.Width / pixelsPerTile,
            PatternTiles = wallTop.Width / pixelsPerTile,
            Ground = GetPlace(ground),
            WallTop = GetPlace(wallTop),
            WallFront = GetPlace(file.GetPiece(fileName, WallFrontRole)),
            LaidGrounds = file.Pieces.Where(piece => !usual.Contains(piece.Key)).ToDictionary(piece => piece.Key, piece => GetPlace(piece.Value)),
            Things = things,
            Fences = fences,
        };
    }

    private static PatternPlace GetPlace(PicturePiece piece)
    {
        return new PatternPlace { X = piece.X, Y = piece.Y, Gap = piece.Gap };
    }

    private static void AddPiece(
        string mark, MapPiece piece, PieceFiles pieceFiles, Dictionary<string, MapThing> things, Dictionary<string, MapFence> fences)
    {
        PicturePiecesFile file = pieceFiles.Read(piece.File);

        if (piece.Joins is not null)
        {
            pieceFiles.CheckFence(mark, piece.File);
        }

        string? usualRole = piece.Piece ?? (piece.Joins is null ? null : MapFences.GetName(FenceSides.None));
        string? side = piece.FromSide is null ? null : GetNameOfPart(mark, piece.FromSide);
        pieceFiles.Add(things, mark, CreateThing(file, file.GetPiece(piece.File, usualRole)) with { FromSide = side });

        if (side is not null)
        {
            things[side] = CreateThing(file, file.GetPiece(piece.File, piece.FromSide));
        }

        if (piece.Joins is not null)
        {
            fences[mark] = CreateFence(mark, piece.Joins, file, things);
        }
    }

    /// <summary>The roles of its pieces are the names of the sides, so nobody has to say which is which.</summary>
    private static MapFence CreateFence(string mark, IReadOnlyList<string> joins, PicturePiecesFile file, Dictionary<string, MapThing> things)
    {
        Dictionary<string, string> pieces = [];

        foreach (string sides in MapFences.AllNames.Where(file.Pieces.ContainsKey))
        {
            string part = GetNameOfPart(mark, sides);
            things[part] = CreateThing(file, file.Pieces[sides]);
            pieces.Add(sides, part);
        }

        return new MapFence { Joins = joins, Pieces = pieces };
    }

    /// <summary>A thing that no map names by itself, such as the corner of a fence.</summary>
    private static string GetNameOfPart(string mark, string role)
    {
        return $"{mark}/{role}";
    }

    private static MapThing CreateThing(PicturePiecesFile file, PicturePiece piece)
    {
        return new MapThing
        {
            Picture = file.Picture,
            Part = new PicturePart { X = piece.X, Y = piece.Y, Width = piece.Width, Height = piece.Height },
            Below = piece.Below ?? 0,
            TilesWide = piece.TilesWide,
            IsFlat = piece.IsFlat ?? false,
        };
    }
}
