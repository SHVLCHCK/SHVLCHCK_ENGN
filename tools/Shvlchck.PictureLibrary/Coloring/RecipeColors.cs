// 270101_code
// 270101_documentation
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Graphics;

namespace Shvlchck.PictureLibrary.Coloring;

/// <summary>The colors of a picture, as its recipe has them. Changing one gives a new object, and the old one stays as it was.</summary>
internal sealed partial class RecipeColors : IEquatable<RecipeColors>
{
    /// <summary>The file with the colors of most recipes.</summary>
    private const string ColorsFileName = "colors.json";

    /// <summary>The file of a cartoon ground or wall, which has its colors beside everything else.</summary>
    private const string SurfacesFileName = "surfaces.json";

    private const string Outline = "outline";

    private static readonly (string Key, string Name)[] ToneNames = [("line", "Edge"), ("dark", "Shade"), ("middle", "Middle"), ("light", "Light")];

    /// <summary>What can be around others, or under them. People look for it last.</summary>
    private static readonly string[] LastNames = ["ink", "shadow", Outline];

    /// <summary>The file as it is in the library.</summary>
    private readonly string firstText;

    /// <summary>How the file writes each color, by its path.</summary>
    private readonly IReadOnlyDictionary<string, string> firstColors;

    private RecipeColors(
        string fileName, string firstText, IReadOnlyDictionary<string, string> firstColors, IReadOnlyList<Color> fixedColors, IReadOnlyList<ColorGroup> groups)
    {
        FileName = fileName;
        this.firstText = firstText;
        this.firstColors = firstColors;
        FixedColors = fixedColors;
        Groups = groups;
    }

    /// <summary>Gets the name of the file with the colors.</summary>
    public string FileName { get; }

    /// <summary>Gets the colors.</summary>
    public IReadOnlyList<ColorGroup> Groups { get; }

    /// <summary>Gets the colors that the recipe has in other places, such as the line around a cartoon. Nobody can change them here.</summary>
    public IReadOnlyList<Color> FixedColors { get; }

    /// <summary>Gets whether a color is different from the first one.</summary>
    public bool IsChanged => FindChanges().Count > 0;

    /// <summary>Says why the colors of a picture cannot be changed.</summary>
    /// <param name="picture">The picture.</param>
    /// <returns>One sentence, or null when they can be changed.</returns>
    public static string? FindReasonAgainst(LibraryPicture picture)
    {
        return picture.Card.Recipe switch
        {
            null => "Its colors cannot be changed, because there is only the finished picture.",
            PictureRecipe.Code => "Its colors cannot be changed here, because a program draws it, with the colors in its code.",
            _ => null,
        };
    }

    /// <summary>Finds the colors in the files of a recipe.</summary>
    /// <param name="recipe">The contents of the files, by their names.</param>
    /// <param name="picture">The name of the picture.</param>
    /// <exception cref="ShvlchckException">Thrown when no file has colors.</exception>
    public static RecipeColors Read(IReadOnlyDictionary<string, byte[]> recipe, string picture)
    {
        string fileName = new[] { ColorsFileName, SurfacesFileName }.FirstOrDefault(recipe.ContainsKey)
            ?? throw new ShvlchckException(
                LibraryPictures.ErrorCode, $"The recipe of '{picture}' has no {ColorsFileName} and no {SurfacesFileName}, so it has no colors to change.");
        string text = Encoding.UTF8.GetString(recipe[fileName]);
        using JsonDocument file = JsonDocument.Parse(text);
        List<FoundGroup> found = fileName == ColorsFileName ? FindMaterials(file.RootElement) : FindSurfaces(file.RootElement);
        FoundGroup[] sorted = [.. found.Where(group => group.Tones.Count > 0).OrderBy(group => Array.IndexOf(LastNames, group.Key))];
        IReadOnlyList<string> names = ColorNames.Find([.. sorted.Select(group => group.Key)], picture);
        ColorGroup[] groups = [.. sorted.Zip(names, (group, name) => new ColorGroup(group.Path, name, group.Tones, group.Main))];
        Color[] fixedColors =
        [
            .. recipe.Where(other => other.Key != fileName).SelectMany(other => FindWrittenColors(Encoding.UTF8.GetString(other.Value)))
                .Concat(FindWrittenColors(text).Except(groups.SelectMany(group => group.Tones).Select(tone => tone.Color)))
                .Distinct(),
        ];
        return new RecipeColors(fileName, text, groups.SelectMany(group => group.Tones).ToDictionary(tone => tone.Path, WriteColor), fixedColors, groups);
    }

    /// <summary>Gives the same with one other color.</summary>
    /// <param name="group">The changed color.</param>
    public RecipeColors With(ColorGroup group)
    {
        return new RecipeColors(FileName, firstText, firstColors, FixedColors, [.. Groups.Select(old => old.Path == group.Path ? group : old)]);
    }

    /// <summary>
    /// Lists every color that can be in the picture. What can be around everything comes first, because that is the most likely one where two are
    /// the same. The list of other colors of the same picture has the same order.
    /// </summary>
    /// <returns>Each color with a number for its material. A fixed color has a number of its own.</returns>
    public IReadOnlyList<(Color Color, int Material)> ListAll()
    {
        return
        [
            .. FixedColors.Select((color, index) => (color, Groups.Count + index)),
            .. Groups.Index().OrderByDescending(group => FindLastName(group.Item)).SelectMany(
                group => group.Item.Tones.Select(tone => (tone.Color, group.Index))),
        ];
    }

    /// <summary>Gives the file with these colors. Everything else in it is as before, down to the last space.</summary>
    public string WriteText()
    {
        return JsonTextPatch.SetAll(firstText, FindChanges());
    }

    /// <summary>Gives the same in another order: the colors that cover most of a picture come first. One that is nowhere to be seen is left out.</summary>
    /// <param name="pictures">The drawn picture, in one or several sheets.</param>
    public RecipeColors SortBy(IEnumerable<Image> pictures)
    {
        Dictionary<Color, int> pixels = CountPixels(pictures);
        (ColorGroup Group, int Pixels)[] counted =
        [
            .. Groups.Select(group => (group, group.Tones.Select(tone => tone.Color).Distinct().Sum(color => pixels.GetValueOrDefault(color)))),
        ];
        IEnumerable<ColorGroup> sorted = counted
            .Where(color => color.Pixels > 0)
            .OrderBy(color => IsLast(color.Group))
            .ThenByDescending(color => color.Pixels)
            .Select(color => color.Group);
        return new RecipeColors(FileName, firstText, firstColors, FixedColors, [.. sorted]);
    }

    public bool Equals(RecipeColors? other)
    {
        return other is not null
            && firstText == other.firstText
            && Groups.SelectMany(group => group.Tones).SequenceEqual(other.Groups.SelectMany(group => group.Tones));
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as RecipeColors);
    }

    public override int GetHashCode()
    {
        return Groups.SelectMany(group => group.Tones).Aggregate(firstText.GetHashCode(), HashCode.Combine);
    }

    private static IEnumerable<Color> FindWrittenColors(string text)
    {
        return WrittenColor().Matches(text).Select(match => DataColorConverter.Read(match.Groups[1].Value)).OfType<Color>();
    }

    [GeneratedRegex("\"(#[0-9a-fA-F]+)\"")]
    private static partial Regex WrittenColor();

    private static bool IsLast(ColorGroup group)
    {
        return FindLastName(group) >= 0;
    }

    private static int FindLastName(ColorGroup group)
    {
        return Array.IndexOf(LastNames, group.Path.Split('/')[^1]);
    }

    private static Dictionary<Color, int> CountPixels(IEnumerable<Image> pictures)
    {
        Dictionary<Color, int> pixels = [];

        foreach (Image picture in pictures)
        {
            for (int y = 0; y < picture.Height; y++)
            {
                for (int x = 0; x < picture.Width; x++)
                {
                    Color color = picture.GetPixel(x, y);
                    CollectionsMarshal.GetValueRefOrAddDefault(pixels, color, out _)++;
                }
            }
        }

        return pixels;
    }

    private static string WriteColor(ColorTone tone)
    {
        return DataColorConverter.Write(tone.Color);
    }

    /// <summary>Gives the changed colors as the file writes them, by their paths.</summary>
    private Dictionary<string, string> FindChanges()
    {
        return Groups
            .SelectMany(group => group.Tones)
            .Where(tone => WriteColor(tone) != firstColors[tone.Path])
            .ToDictionary(tone => tone.Path, tone => JsonTextPatch.Quote(WriteColor(tone)));
    }

    private static List<FoundGroup> FindMaterials(JsonElement file)
    {
        List<FoundGroup> groups = [];

        foreach (string list in (string[])["materials", "colors"])
        {
            if (file.TryGetProperty(list, out JsonElement materials))
            {
                groups.AddRange(materials.EnumerateObject().Select(material => FindTones(material.Name, $"{list}/{material.Name}", material.Value)));
            }
        }

        groups.Add(FindOne(Outline, Outline, file));
        return groups;
    }

    private static List<FoundGroup> FindSurfaces(JsonElement file)
    {
        List<FoundGroup> groups = [];

        foreach (JsonProperty earth in file.GetProperty("earth").EnumerateObject())
        {
            string path = $"earth/{earth.Name}";
            groups.Add(FindTones(earth.Name, path, earth.Value));
            groups.Add(FindOne("pebbles", $"{path}/pebbleColor", earth.Value));

            if (earth.Value.TryGetProperty("roots", out JsonElement roots) && roots.ValueKind == JsonValueKind.Object)
            {
                groups.Add(FindOne("roots", $"{path}/roots/color", roots));
            }
        }

        foreach (JsonProperty wall in file.GetProperty("walls").EnumerateObject())
        {
            string path = $"walls/{wall.Name}";
            groups.Add(FindStones($"{path}/stones", wall.Value.GetProperty("stones")));
            groups.Add(FindOne("gaps", $"{path}/gapColor", wall.Value));
        }

        foreach (JsonProperty panel in file.GetProperty("panels").EnumerateObject())
        {
            groups.AddRange(
                ((string[])["wood", "rail", "paper", "stripe"]).Select(part => FindOne(part, $"panels/{panel.Name}/{part}", panel.Value)));
        }

        return groups;
    }

    /// <summary>Finds the tones of one color, from its edge to where the light falls on it.</summary>
    private static FoundGroup FindTones(string key, string path, JsonElement element)
    {
        List<ColorTone> tones = [];

        foreach ((string toneKey, string name) in ToneNames)
        {
            if (FindColor(element, toneKey) is Color color)
            {
                tones.Add(new ColorTone($"{path}/{toneKey}", name, color));
            }
        }

        return new FoundGroup(key, path, tones, Math.Max(0, tones.FindIndex(tone => tone.Path.EndsWith("/middle", StringComparison.Ordinal))));
    }

    /// <summary>Finds a color without tones. Its value is the last step of the path.</summary>
    private static FoundGroup FindOne(string key, string path, JsonElement around)
    {
        return new FoundGroup(key, path, FindColor(around, path.Split('/')[^1]) is Color color ? [new ColorTone(path, "Color", color)] : [], 0);
    }

    /// <summary>Finds the stones of a wall, of which each can have a color of its own. The one in the middle between dark and light stands for all.</summary>
    private static FoundGroup FindStones(string path, JsonElement stones)
    {
        List<ColorTone> tones =
        [
            .. stones.EnumerateArray()
                .Select((stone, index) => (Color: DataColorConverter.Read(stone.GetString()), Index: index))
                .Where(stone => stone.Color is not null)
                .Select(stone => new ColorTone($"{path}/[{stone.Index}]", $"Stone {stone.Index + 1}", stone.Color!.Value)),
        ];
        ColorTone? middle = tones.OrderBy(tone => OkColor.From(tone.Color).Lightness).ElementAtOrDefault(tones.Count / 2);
        return new FoundGroup("stones", path, tones, middle is null ? 0 : tones.IndexOf(middle));
    }

    private static Color? FindColor(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? DataColorConverter.Read(value.GetString())
            : null;
    }

    private sealed record FoundGroup(string Key, string Path, IReadOnlyList<ColorTone> Tones, int Main);
}
