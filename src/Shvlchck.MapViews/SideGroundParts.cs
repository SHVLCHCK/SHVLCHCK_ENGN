// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.TileMaps;

namespace Shvlchck.MapViews;

/// <summary>What a map that is seen from the side is drawn from, whether its numbers are in its <c>ground.json</c> or in files with pieces.</summary>
internal sealed record SideGroundParts
{
    /// <summary>What the roles of a ground begin with, such as <c>ground-solid</c>.</summary>
    private const string GroundRole = "ground-";

    private const string TopEnding = "-top";

    public required string Picture { get; init; }

    public required int PixelsPerTile { get; init; }

    public required IReadOnlyDictionary<TileShape, SideShape> Shapes { get; init; }

    public required SidePiece Left { get; init; }

    public required SidePiece Right { get; init; }

    public required SidePiece TopLeftEnd { get; init; }

    public required SidePiece TopRightEnd { get; init; }

    /// <summary>Gets the things by their marks, each with the picture that it is in.</summary>
    public required IReadOnlyDictionary<string, (SidePiece Piece, string Picture)> Things { get; init; }

    /// <summary>Reads the file, and the files with pieces that it names.</summary>
    /// <exception cref="ShvlchckException">Thrown when one of them is missing or has a mistake.</exception>
    public static SideGroundParts Read(GameData data, string fileName)
    {
        SideGroundFile file = data.Read(fileName, SideGroundFile.Format);
        PieceFiles.CheckGround(
            fileName,
            file.GroundPieces is not null,
            ("shapes", file.Shapes),
            ("left", file.Left),
            ("right", file.Right),
            ("topLeftEnd", file.TopLeftEnd),
            ("topRightEnd", file.TopRightEnd));

        PieceFiles pieceFiles = new(data, fileName, file.PixelsPerTile);
        Dictionary<string, (SidePiece Piece, string Picture)> things = [];

        foreach ((string mark, SidePiece thing) in file.Things ?? new Dictionary<string, SidePiece>())
        {
            things.Add(mark, (thing, GetPicture(file, fileName)));
        }

        foreach ((string mark, SideMapPiece piece) in file.Pieces ?? new Dictionary<string, SideMapPiece>())
        {
            PicturePiecesFile picture = pieceFiles.Read(piece.File);
            pieceFiles.Add(things, mark, (CreateThing(picture.GetPiece(piece.File, piece.Piece), file.PixelsPerTile), picture.Picture));
        }

        return file.GroundPieces is string groundPieces
            ? CreateFromPieces(pieceFiles.Read(groundPieces), groundPieces, things)
            : new SideGroundParts
            {
                Picture = GetPicture(file, fileName),
                PixelsPerTile = file.PixelsPerTile,
                Shapes = file.Shapes!.ToDictionary(shape => ReadShape(fileName, shape.Key), shape => shape.Value),
                Left = file.Left!,
                Right = file.Right!,
                TopLeftEnd = file.TopLeftEnd!,
                TopRightEnd = file.TopRightEnd!,
                Things = things,
            };
    }

    private static string GetPicture(SideGroundFile file, string fileName)
    {
        return file.Picture ?? throw MapViewErrorCodes.CreateError(
            fileName, "'picture' is missing. Add the picture with the pieces that have numbers here.");
    }

    private static TileShape ReadShape(string fileName, string name)
    {
        return Enum.TryParse(name, ignoreCase: true, out TileShape shape) && Enum.IsDefined(shape)
            ? shape
            : throw MapViewErrorCodes.CreateError(fileName, $"'shapes' has '{name}', which is not the shape of a tile.");
    }

    private static SideGroundParts CreateFromPieces(
        PicturePiecesFile file, string fileName, IReadOnlyDictionary<string, (SidePiece Piece, string Picture)> things)
    {
        Dictionary<TileShape, SideShape> shapes = [];

        foreach (TileShape shape in Enum.GetValues<TileShape>())
        {
            if (FindRole(file, shape) is string role)
            {
                shapes.Add(shape, new SideShape
                {
                    Body = CreatePiece(file.Pieces[role]),
                    Top = file.Pieces.TryGetValue(role + TopEnding, out PicturePiece? top) ? CreatePiece(top) : null,
                });
            }
        }

        return new SideGroundParts
        {
            Picture = file.Picture,
            PixelsPerTile = file.PixelsPerTile!.Value,
            Shapes = shapes,
            Left = GetEdge("left"),
            Right = GetEdge("right"),
            TopLeftEnd = GetEdge("topLeftEnd"),
            TopRightEnd = GetEdge("topRightEnd"),
            Things = things,
        };

        SidePiece GetEdge(string name)
        {
            return CreatePiece(file.GetPiece(fileName, GroundRole + name));
        }
    }

    /// <summary>A shape is a part of the ground, such as <c>ground-solid</c>, or something of its own, such as <c>ledge-ledge</c>.</summary>
    private static string? FindRole(PicturePiecesFile file, TileShape shape)
    {
        string name = shape.ToString();
        name = char.ToLowerInvariant(name[0]) + name[1..];
        string[] roles = [GroundRole + name, $"{name}-{name}"];
        return roles.FirstOrDefault(file.Pieces.ContainsKey);
    }

    /// <summary>
    /// The file with the pieces counts from the tile on which a thing stands, or from which it hangs. Its mark is on the empty tile beside that one.
    /// </summary>
    private static SidePiece CreateThing(PicturePiece piece, int pixelsPerTile)
    {
        SidePiece thing = CreatePiece(piece);
        bool hangs = thing.Top < pixelsPerTile;
        return thing with { Top = thing.Top + (hangs ? pixelsPerTile : -pixelsPerTile) };
    }

    private static SidePiece CreatePiece(PicturePiece piece)
    {
        return new SidePiece
        {
            X = piece.X,
            Y = piece.Y,
            Width = piece.Width,
            Height = piece.Height,
            Left = piece.Left ?? 0,
            Top = piece.Top ?? piece.Height,
            Columns = piece.Columns ?? 1,
            Rows = piece.Rows ?? 1,
        };
    }
}
