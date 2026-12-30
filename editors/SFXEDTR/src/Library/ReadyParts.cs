// 261228_code
// 261228_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Something that looks good already, to begin a part with.</summary>
/// <param name="Name">What people read.</param>
/// <param name="About">What it is, in one sentence.</param>
/// <param name="Kind">The kind under which it is offered.</param>
/// <param name="Text">A whole effect with only these parts, so they are copied as parts of any other effect are.</param>
internal sealed record ReadyMadePart(string Name, string About, string Kind, string Text);

/// <summary>The small choice of parts for each kind. Each one is an effect file in the folder <c>parts</c>.</summary>
internal static class ReadyParts
{
    public const string Folder = "parts/";

    /// <summary>Reads all of them, in the order of the kinds.</summary>
    public static IReadOnlyList<ReadyMadePart> Read(GameData data)
    {
        return
        [
            .. data.FileNames.Where(name => name.StartsWith(Folder, StringComparison.Ordinal))
                .Order(StringComparer.Ordinal)
                .Select(name => Create(data.ReadBytes(name)))
                .OrderBy(part => PartKind.Find(part.Kind).Order),
        ];
    }

    private static ReadyMadePart Create(byte[] contents)
    {
        EffectFile file = EffectText.ReadAsWritten(contents);
        string text = Encoding.UTF8.GetString(contents);

        // Somebody who looks for a tail finds it with the bands, although something must fly in front of it.
        string id = file.Parts!.OfType<RibbonPart>().FirstOrDefault()?.Id ?? file.Parts![0].Id;
        return new ReadyMadePart(file.Name, file.About, PartKind.FindName(text, id), text);
    }
}
