// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.MapViews;
using Shvlchck.Tests.Shared;
using Shvlchck.TileMaps;

namespace Shvlchck.Graphics.Tests;

/// <summary>Draws a village with every cartoon of the library that belongs on a map seen from above.</summary>
/// <remarks>The pictures come from the library itself, so a cartoon that is drawn again in another way fails here until somebody has looked at it.</remarks>
[Collection(GraphicsCard.CollectionName)]
public sealed class CartoonVillageTests(GraphicsCard graphicsCard) : DrawingTest(graphicsCard)
{
    private const int TileInPicture = 32;
    private const string GroundFile = "ground.json";

    private static readonly string Library = Path.Combine(SavedSchema.FindRepository(), "editors/IMGEDTR/src/data/pictures");

    /// <summary>A thing that covers several tiles has its sign on the left one of the lowest row.</summary>
    private static readonly string[] Village =
    [
        "##############################",
        "#######......########....#####",
        "###....p..p......##..p..p.####",
        "#.p........................p.#",
        ".....p................p..-..p.",
        ".p....................HHHGHHHH",
        ".........................-....",
        "..C.......T.....R........-..a.",
        ".........b...........f...-....",
        ".l..f...l....l.....l....l-....",
        "..------------------------....",
        "..-.s......-..B..........-.hhh",
        "..-........-.......M.....-.h..",
        "..-.FFFgFF.-.W...ox...l..-.h.a",
        "..-.F.b..F.-..,,,,,,,....-.h..",
        "..-.Ffff.F.-,,,,,,,,,,,..-.h.f",
        "..-.F..b.F.-..,,,,,,,,...-.hhh",
        "..-.FFFFFF.-.............-....",
        "..-........-.wwwwwwwww...-.b..",
        "..-.D...o..-.w.......w...-..a.",
        "..-......x.-.w~~~~...w.f.-....",
        "..----------.~~~~~~~.w...-hhhh",
        ".a..........~~~~~~~~~.a..-h...",
        "..f..b..f...~~~~~~~~~~...-h.b.",
    ];

    private static readonly Dictionary<char, (string Mark, string? Picture, string? Entry)> Signs = new()
    {
        ['C'] = ("cottage", "cartoon-cottage", null),
        ['T'] = ("tall-house", "cartoon-tall-house", null),
        ['R'] = ("round-house", "cartoon-round-house", null),
        ['D'] = ("shed", "cartoon-shed", null),
        ['M'] = ("market-stall", "cartoon-market-stall", null),
        ['W'] = ("well", "cartoon-well", null),
        ['F'] = ("fence", "cartoon-wooden-fence", "\"joins\": [\"gate\"]"),
        ['g'] = ("gate", "cartoon-wooden-fence", "\"piece\": \"gate-open\", \"fromSide\": \"gate-side-open\""),
        ['h'] = ("hedge", "cartoon-hedge", "\"joins\": []"),
        ['w'] = ("low-wall", "cartoon-low-wall", "\"joins\": []"),
        ['H'] = ("high-wall", "cartoon-high-wall", "\"joins\": [\"gateway\"]"),
        ['G'] = ("gateway", "cartoon-high-wall", "\"piece\": \"gate-open\", \"fromSide\": \"gate-side-open\""),
        ['a'] = ("apple-tree", "cartoon-apple-tree", null),
        ['p'] = ("fir", "cartoon-fir", null),
        ['b'] = ("berry-bush", "cartoon-berry-bush", null),
        ['f'] = ("wild-flowers", "cartoon-wild-flowers", null),
        ['l'] = ("street-lamp", "cartoon-street-lamp", null),
        ['s'] = ("signpost", "cartoon-signpost", null),
        ['B'] = ("bench", "cartoon-bench", null),
        ['o'] = ("barrel", "cartoon-barrel", null),
        ['x'] = ("crate", "cartoon-crate", null),
        ['-'] = ("path", null, null),
        [','] = ("soft-ground", null, null),
        ['~'] = ("water", null, null),
    };

    [Fact]
    public void TheVillageLooksAsSaved()
    {
        SavedPicture.AssertLooksLike("CartoonVillage.png", DrawVillage(TileInPicture));
    }

    /// <summary>Everybody who adds a cartoon for such a map shows it here.</summary>
    [Fact]
    public void EveryCartoonForAMapFromAboveIsInTheVillage()
    {
        IEnumerable<string> cartoons = Directory.GetDirectories(Library, "cartoon-*")
            .Where(folder => File.ReadAllText(Path.Combine(folder, "card.json")).Contains("\"cartoonMap", StringComparison.Ordinal))
            .Select(folder => Path.GetFileName(folder));
        IEnumerable<string> shown = Village.SelectMany(row => row).Distinct().Where(Signs.ContainsKey).Select(sign => Signs[sign].Picture).OfType<string>();

        Assert.Equal(cartoons.Order(StringComparer.Ordinal), shown.Append("cartoon-village-ground").Distinct().Order(StringComparer.Ordinal));
    }

    private Image DrawVillage(int pixelsOfTile)
    {
        using TemporaryFolder folder = new();
        CopyPictures(folder);
        IEnumerable<string> entries = Signs.Values
            .Where(sign => sign.Picture is not null)
            .Select(sign => $$""" "{{sign.Mark}}": { "file": "pictures/{{sign.Picture}}/{{sign.Picture}}.json"{{(sign.Entry is null ? "" : $", {sign.Entry}")}} } """);
        File.WriteAllText(folder.PathTo(GroundFile), $$"""
            {
              "formatVersion": 1, "pixelsPerTile": 96, "isSmooth": true,
              "groundPieces": "pictures/cartoon-village-ground/cartoon-village-ground.json",
              "pieces": { {{string.Join(", ", entries)}} }
            }
            """);
        TileMap map = MarkedMaps.Read(Signs.ToDictionary(sign => sign.Key, sign => sign.Value.Mark), Village);
        using GameData data = GameData.OpenFolder(folder.FullPath);
        using MapGround ground = MapGround.Load(data, GroundFile, map, Device);
        return Draw(ground, map, pixelsOfTile);
    }

    private Image Draw(MapGround ground, TileMap map, int pixelsOfTile)
    {
        ScreenSize size = new(map.Columns * pixelsOfTile, map.Rows * pixelsOfTile);
        using ImageRenderer renderer = CreateRenderer(size, hasSmoothEdges: false);
        Camera view = new() { ViewHeight = map.Rows, Target = new Vector3(map.Columns / 2f, map.Rows / 2f, 0f) };
        Frame.Begin(blend: 1f, size);
        Frame.UseCamera(view);
        MapOrder order = new();
        ground.Draw(Frame, TilesInView.Find(view, size), order);
        order.Sort();

        for (int index = 0; index < order.Count; index++)
        {
            ground.DrawStanding(Frame, order[index]);
        }

        return renderer.Draw(Frame);
    }

    private static void CopyPictures(TemporaryFolder folder)
    {
        foreach (string picture in Signs.Values.Select(sign => sign.Picture).OfType<string>().Append("cartoon-village-ground").Distinct())
        {
            Directory.CreateDirectory(folder.PathTo("pictures", picture));

            foreach (string ending in new[] { ".png", ".json" })
            {
                File.Copy(Path.Combine(Library, picture, picture + ending), folder.PathTo("pictures", picture, picture + ending));
            }
        }
    }
}
