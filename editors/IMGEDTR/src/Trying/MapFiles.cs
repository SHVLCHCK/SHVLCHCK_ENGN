// 270101_code
// 270101_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.MapViews;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>What the map is drawn with.</summary>
/// <param name="Style">The style of both, because pixel art and cartoons have tiles of other sizes.</param>
/// <param name="HasReserved">Whether reserved pictures can be chosen too.</param>
/// <param name="Set">The name of the set, or null for the first one.</param>
/// <param name="Ground">The name of the ground, or null for the one that fits the set best.</param>
internal sealed record MapWish(PictureStyle Style, bool HasReserved, string? Set, string? Ground);

/// <summary>A picture for the map, with its pieces.</summary>
internal sealed record MapChoice(LibraryPicture Picture, PicturePiecesFile Pieces)
{
    private static readonly string[] UsualRoles = ["ground", "wall-top", "wall-front"];

    /// <summary>Whether the set has a gate, from the front and from the side.</summary>
    public bool HasGate => new[] { MapDrawing.GateShut, MapDrawing.GateOpen, MapFiles.GateSideShut, MapFiles.GateSideOpen }.All(Pieces.Pieces.ContainsKey);

    /// <summary>The marks of the other grounds of a ground.</summary>
    public IReadOnlyList<string> OtherGrounds => [.. Pieces.Pieces.Keys.Except(UsualRoles)];

    /// <summary>Says whether a picture is a set that somebody can draw with: seen from above, with a piece for every way to go on.</summary>
    public static bool IsSet(PictureCard card, PicturePiecesFile pieces)
    {
        return BelongsOnMap(card, pieces) && card.Kind != PictureKind.Ground && MapFences.AllNames.All(pieces.Pieces.ContainsKey);
    }

    /// <summary>Says whether a picture is a ground for the whole map.</summary>
    public static bool IsGround(PictureCard card, PicturePiecesFile pieces)
    {
        return BelongsOnMap(card, pieces) && card.Kind == PictureKind.Ground && UsualRoles.All(pieces.Pieces.ContainsKey);
    }

    private static bool BelongsOnMap(PictureCard card, PicturePiecesFile pieces)
    {
        return card.View == PictureView.FromAbove && pieces.PixelsPerTile is not null;
    }
}

/// <summary>Everything that a map needs. Reading it takes a moment, so it happens beside the program.</summary>
/// <param name="Sets">The sets that can be chosen.</param>
/// <param name="Grounds">The grounds that can be chosen.</param>
/// <param name="Set">The chosen set.</param>
/// <param name="Ground">The chosen ground.</param>
/// <param name="Data">The files of both, with the <c>ground.json</c> that a game would have for them.</param>
/// <param name="Images">The pictures of both, by their paths.</param>
internal sealed record MapFiles(
    IReadOnlyList<MapChoice> Sets,
    IReadOnlyList<MapChoice> Grounds,
    MapChoice Set,
    MapChoice Ground,
    GameData Data,
    IReadOnlyDictionary<string, Image> Images)
{
    public const string GroundFile = "ground.json";
    public const string GateSideShut = "gate-side-shut";
    public const string GateSideOpen = "gate-side-open";

    public bool IsPixelArt => Set.Picture.Card.Style == PictureStyle.PixelArt;

    public int PixelsPerTile => Ground.Pieces.PixelsPerTile!.Value;

    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake, or there is no set or ground of the style.</exception>
    public static MapFiles Read(GameData data, LibraryPictures library, MapWish wish)
    {
        PictureFiles files = new(data);
        MapChoice[] choices =
        [
            .. library.Pictures
                .Where(picture => picture.Card.Style == wish.Style && picture.Card.View == PictureView.FromAbove && (wish.HasReserved || !picture.IsReserved))
                .Where(picture => picture.Card.Kind is PictureKind.Fence or PictureKind.Ground && files.FindParts(picture) == PictureParts.Pieces)
                .Select(picture => new MapChoice(picture, files.ReadPieces(picture))),
        ];
        MapChoice[] sets = [.. choices.Where(choice => MapChoice.IsSet(choice.Picture.Card, choice.Pieces))];
        MapChoice[] grounds = [.. choices.Where(choice => MapChoice.IsGround(choice.Picture.Card, choice.Pieces))];

        if (sets.Length == 0 || grounds.Length == 0)
        {
            throw new ShvlchckException(LibraryPictures.ErrorCode, "The library has no set and ground of this style. Add both before you try them on a map.");
        }

        MapChoice set = sets.FirstOrDefault(choice => choice.Picture.Name == wish.Set) ?? sets[0];
        MapChoice ground = grounds.FirstOrDefault(choice => choice.Picture.Name == wish.Ground)
            ?? grounds.MinBy(choice => FindDistance(choice.Picture.Card, set.Picture.Card))!;
        Dictionary<string, Image> images = new[] { set.Pieces.Picture, ground.Pieces.Picture }.Distinct().ToDictionary(path => path, path => Image.Load(data, path));
        return new MapFiles(sets, grounds, set, ground, CreateData(data, set, ground), images);
    }

    /// <summary>Says how well a ground fits a set. The first theme on a card says most about a picture.</summary>
    private static int FindDistance(PictureCard ground, PictureCard set)
    {
        int place = ground.Themes.ToList().IndexOf(set.Themes[0]);
        return place < 0 ? int.MaxValue : place;
    }

    private static GameData CreateData(GameData library, MapChoice set, MapChoice ground)
    {
        Dictionary<string, byte[]> files = new() { [GroundFile] = Encoding.UTF8.GetBytes(WriteGroundFile(set, ground)) };

        foreach (MapChoice choice in new[] { set, ground })
        {
            files[GetPiecesPath(choice)] = library.ReadBytes(GetPiecesPath(choice));
            files[choice.Pieces.Picture] = library.ReadBytes(choice.Pieces.Picture);
        }

        return GameData.OpenFiles(files, "the map");
    }

    /// <summary>Writes what a game has in its <c>ground.json</c> for the same set and ground.</summary>
    private static string WriteGroundFile(MapChoice set, MapChoice ground)
    {
        string path = GetPiecesPath(set);
        string gates = set.HasGate
            ? $$"""
                , "{{MapDrawing.GateShut}}": { "file": "{{path}}", "piece": "{{MapDrawing.GateShut}}", "fromSide": "{{GateSideShut}}" }
                , "{{MapDrawing.GateOpen}}": { "file": "{{path}}", "piece": "{{MapDrawing.GateOpen}}", "fromSide": "{{GateSideOpen}}" }
                """
            : "";
        return $$"""
            {
              "formatVersion": 1,
              "pixelsPerTile": {{ground.Pieces.PixelsPerTile}},
              "isSmooth": {{(ground.Picture.Card.Style == PictureStyle.Cartoon ? "true" : "false")}},
              "groundPieces": "{{GetPiecesPath(ground)}}",
              "pieces": {
                "{{MapDrawing.Fence}}": { "file": "{{path}}", "joins": ["{{MapDrawing.GateShut}}", "{{MapDrawing.GateOpen}}"] }{{gates}}
              }
            }
            """;
    }

    private static string GetPiecesPath(MapChoice choice)
    {
        return LibraryPictures.GetPath(choice.Picture.Name, $"{choice.Picture.Name}.json");
    }
}
