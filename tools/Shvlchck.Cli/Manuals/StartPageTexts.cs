// 261229_code
// 261229_documentation
using System.Text.Json;
using Shvlchck.Manuals;

namespace Shvlchck.Cli.Manuals;

/// <summary>A large link at the top of the start page.</summary>
/// <param name="Manual">The folder that holds <c>docs</c>, from the engine's folder, such as "editors/Shelf".</param>
/// <param name="Title">The words of the link.</param>
/// <param name="About">A sentence below them.</param>
internal sealed record StartLink(string Manual, string Title, string About);

/// <summary>Every sentence of the start page that does not come from a manual, as <c>docs/index.json</c> has them.</summary>
internal sealed record StartPageTexts(
    string Title,
    string Intro,
    string StartHeading,
    IReadOnlyList<StartLink> Start,
    string EngineHeading,
    IReadOnlyDictionary<string, string> EnginePages,
    IReadOnlyDictionary<string, string> EditorHeadings,
    string MorePagesHeading,
    string GamesHeading,
    string GamesNote,
    string RepositoryLink)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>Reads the file.</summary>
    /// <param name="path">The full path of <c>docs/index.json</c>.</param>
    /// <exception cref="ManualException">Thrown when the file has a mistake.</exception>
    public static StartPageTexts Read(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<StartPageTexts>(File.ReadAllText(path), Options)
                ?? throw new ManualException("docs/index.json is empty.");
        }
        catch (JsonException exception)
        {
            throw new ManualException($"docs/index.json has a mistake: {exception.Message}");
        }
    }
}
