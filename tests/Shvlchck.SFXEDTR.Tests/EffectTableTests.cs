// 261229_code
// 261229_documentation
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

public sealed class EffectTableTests
{
    private const string GuidePath = "docs/man/AI-Guide.md";
    private const string CandidatePath = "artifacts/docs/man/AI-Guide.md";

    private static readonly IReadOnlyList<TableEffect> Effects = EffectTable.ReadEffects(
        Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data/effects"));

    [Fact]
    public void EveryGroupOfTheLibraryIsDescribedAndNoOtherOne()
    {
        IEnumerable<(string, string)> inLibrary = Effects.Select(effect => (effect.Theme, effect.Group)).Distinct().Order();
        IEnumerable<(string, string)> described = EffectTable.Groups.Select(group => (group.Theme, group.Group)).Order();

        Assert.Equal(inLibrary, described);
    }

    /// <summary>When an effect is added, renamed or moved, this fails and says how to bring the guide up to date.</summary>
    [Fact]
    public void TheTableInTheGuideFitsTheFilesOfTheLibrary()
    {
        string root = SavedSchema.FindRepository();
        string guide = File.ReadAllText(Path.Combine(root, GuidePath)).ReplaceLineEndings("\n");
        int beginning = guide.IndexOf(EffectTable.Beginning, StringComparison.Ordinal);
        int end = guide.IndexOf(EffectTable.End, StringComparison.Ordinal);
        Assert.True(beginning >= 0 && end > beginning, $"{GuidePath} has no lines '{EffectTable.Beginning}' and '{EffectTable.End}'.");

        string table = EffectTable.Write(Effects);

        if (guide[beginning..(end + EffectTable.End.Length)] == table)
        {
            return;
        }

        string candidate = Path.Combine(root, CandidatePath);
        Directory.CreateDirectory(Path.GetDirectoryName(candidate)!);
        File.WriteAllText(candidate, guide[..beginning] + table + guide[(end + EffectTable.End.Length)..]);
        Assert.Fail($"The table of effects in {GuidePath} is out of date. Run this from the repository folder:\ncp {CandidatePath} {GuidePath}");
    }
}
