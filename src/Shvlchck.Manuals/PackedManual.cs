// 270101_code
// 261229_documentation
using System.Text;
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Manuals;

/// <summary>A manual inside an exported program. Its files are in a folder of their own in the pack with the program's data.</summary>
/// <remarks>
/// The pack has no folders around the manual, so the export finds out where every link and picture leads. The names in a pack are strict, so
/// the files get numbers, and the names that the manual uses are in a list.
/// </remarks>
internal sealed class PackedManual : IManualSource
{
    /// <summary>The folder in the pack. A game with a manual inside cannot have one with this name in its data.</summary>
    public const string FolderName = "manual/";

    /// <summary>The list of all pages.</summary>
    public const string IndexName = FolderName + "index.json";

    private readonly GameData data;
    private readonly Dictionary<string, PackedPage> pages;

    /// <summary>Reads the manual from a pack that has one.</summary>
    /// <param name="data">The data of the program.</param>
    public PackedManual(GameData data)
    {
        this.data = data;
        ManualIndex index = data.Read(IndexName, ManualIndex.Format);
        pages = index.Pages.ToDictionary(page => page.Name);
        Manual = new Manual("", [.. index.Pages.Select(page => Manual.ReadPage(page.Name, page.Name, Encoding.UTF8.GetString(data.ReadBytes(page.File))))]);
    }

    public Manual Manual { get; }

    /// <summary>Makes the files for the pack.</summary>
    /// <param name="source">The manual in its folder.</param>
    /// <returns>The files by their names in the pack.</returns>
    /// <exception cref="ManualException">Thrown when a link or a picture leads nowhere.</exception>
    public static IReadOnlyDictionary<string, byte[]> CreateFiles(IManualSource source)
    {
        Dictionary<string, byte[]> files = [];
        Dictionary<string, string> namesByContent = [];
        List<PackedPage> pages = [];

        foreach (ManualPage page in source.Manual.Pages)
        {
            string file = $"{FolderName}page-{pages.Count + 1}.md";
            files.Add(file, Encoding.UTF8.GetBytes(page.Source));
            pages.Add(new PackedPage
            {
                Name = page.FileName,
                File = file,
                Links = FindLinks(source, page),
                Pictures = PackPictures(source, page, files, namesByContent),
            });
        }

        files.Add(IndexName, ManualIndex.Format.Write(new ManualIndex { Pages = pages }));
        return files;
    }

    public LinkGoal FindGoal(ManualPage page, LinkText link)
    {
        if (!pages[page.FileName].Links.TryGetValue(link.Target, out string? goal))
        {
            return new LinkGoal(null, null, Address: null);
        }

        string[] parts = goal.Split('#', 2);
        return Manual.FindPage(parts[0]) is ManualPage found
            ? new LinkGoal(found, parts.Length > 1 ? parts[1] : null, Address: null)
            : new LinkGoal(null, null, goal);
    }

    public byte[] ReadPicture(ManualPage page, PictureText picture)
    {
        return data.ReadBytes(pages[page.FileName].Pictures[picture.Source]);
    }

    private static Dictionary<string, string> FindLinks(IManualSource source, ManualPage page)
    {
        Dictionary<string, string> goals = [];

        foreach (LinkText link in MarkdownWalk.FindTexts(page.Blocks).OfType<LinkText>())
        {
            LinkGoal goal = source.FindGoal(page, link);
            string heading = goal.HeadingName is null ? "" : $"#{goal.HeadingName}";
            string? address = goal.Page is null ? goal.Address : goal.Page.FileName + heading;

            if (address is not null)
            {
                goals[link.Target] = address;
            }
        }

        return goals;
    }

    /// <summary>Adds the pictures of a page. The same one is there only once, and only the first picture of an animation.</summary>
    private static Dictionary<string, string> PackPictures(
        IManualSource source, ManualPage page, Dictionary<string, byte[]> files, Dictionary<string, string> namesByContent)
    {
        Dictionary<string, string> names = [];

        foreach (PictureText picture in MarkdownWalk.FindTexts(page.Blocks).OfType<PictureText>())
        {
            byte[] content = source.ReadPicture(page, picture);
            content = GifPicture.IsGif(content) ? GifPicture.KeepFirst(content) : content;
            string checksum = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(content));

            if (!namesByContent.TryGetValue(checksum, out string? name))
            {
                name = $"{FolderName}picture-{namesByContent.Count + 1}.{FindExtension(content)}";
                namesByContent.Add(checksum, name);
                files.Add(name, content);
            }

            names[picture.Source] = name;
        }

        return names;
    }

    private static string FindExtension(byte[] content)
    {
        return PictureFile.ReadSize(content)?.ContentType switch
        {
            "image/gif" => "gif",
            "image/jpeg" => "jpg",
            _ => "png",
        };
    }
}

/// <summary>The list of the pages in a pack.</summary>
internal sealed record ManualIndex
{
    public static DataFormat<ManualIndex> Format { get; } = new(
        "manual", version: 1, "The pages of the manual inside an exported program.", ManualsJson.Default.ManualIndex);

    [DataValue("The pages, in the order in which README.md leads to them.")]
    public required IReadOnlyList<PackedPage> Pages { get; init; }
}

/// <summary>A page in a pack.</summary>
internal sealed record PackedPage
{
    [DataValue("The name of the .md file in docs/man.")]
    public required string Name { get; init; }

    [DataValue("Its file in the pack.")]
    public required string File { get; init; }

    [DataValue("Where each link leads: to another page, or to an address on the web. One that is not here leads nowhere for players.")]
    public required IReadOnlyDictionary<string, string> Links { get; init; }

    [DataValue("The file in the pack of each picture.")]
    public required IReadOnlyDictionary<string, string> Pictures { get; init; }
}

/// <summary>The code that .NET generates for reading the list of the pages.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ManualIndex))]
internal sealed partial class ManualsJson : JsonSerializerContext;
