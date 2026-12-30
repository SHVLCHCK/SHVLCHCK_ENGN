// 261229_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Variations that the program makes by chance: they are always right, never too much, and leave alone what they should.</summary>
public sealed class VariationTests
{
    private const string BlastName = "effects/fire-and-blasts/big-blast.json";
    private static readonly HashSet<string> NothingKept = [];
    private static readonly VariationWishes ALot = new(1f);

    private static readonly GameData Library =
        GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));

    public static TheoryData<string> Names => [.. Library.FileNames.Where(EffectShelf.Holds).Order(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(Names))]
    public void AThousandVariationsAreRightAndStayWithinTheLimits(string name)
    {
        const int Count = 1000;
        string text = Read(name);
        EffectFile original = EffectDocument.Read(text);
        VariationMaker maker = new(text, original.Style, NothingKept);
        float most = CountThings(original) * 1.5f;

        Parallel.For(1, Count + 1, chance =>
        {
            // From a little to a lot, so that every strength has its turn.
            string changed = maker.Make(chance, new VariationWishes(chance % 20 * 0.05f + 0.05f));
            EffectFile file = EffectDocument.Read(changed);

            Assert.True(EffectShelf.IsRight(changed), $"{name} with chance {chance}");
            Assert.True(CountThings(file) <= MathF.Max(most, CountThings(original) + 1f) * 1.001f, $"{name} with chance {chance} has too many things.");
            Assert.Equal(DescribeWhatStays(original), DescribeWhatStays(file));
        });
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void NearlyAllVariationsAreNewOnes(string name)
    {
        const int Count = 60;
        string text = Read(name);
        VariationMaker maker = new(text, EffectDocument.Read(text).Style, NothingKept);

        int different = Enumerable.Range(1, Count).Select(chance => maker.Make(chance, ALot)).Where(changed => changed != text).Distinct().Count();

        Assert.True(different >= Count * 0.8f, $"Only {different} of {Count} variations of {name} are new.");
    }

    [Fact]
    public void TheSameChanceGivesTheSameVariation()
    {
        string text = Read(BlastName);

        string first = new VariationMaker(text, ArtStyleName.Realistic, NothingKept).Make(7, ALot);
        string second = new VariationMaker(text, ArtStyleName.Realistic, NothingKept).Make(7, ALot);

        Assert.Equal(first, second);
    }

    [Fact]
    public void WhatIsKeptStaysAsItIs()
    {
        string text = Read(BlastName);
        EffectFile original = EffectDocument.Read(text);
        VariationMaker maker = new(text, original.Style, new HashSet<string> { "fireball", "smoke.size", "#flame" });

        for (int chance = 1; chance <= 200; chance++)
        {
            EffectFile file = EffectDocument.Read(maker.Make(chance, ALot));

            Assert.Equal(FindPart(original, "fireball").ToString(), FindPart(file, "fireball").ToString());
            Assert.Equal(((PuffsPart)FindPart(original, "smoke")).Size, ((PuffsPart)FindPart(file, "smoke")).Size);
            Assert.Equal(original.Colors["flame"], file.Colors["flame"]);
        }
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void OnlyWhatIsWantedChanges(bool changesNumbers, bool changesTimes, bool changesColors)
    {
        string text = Read(BlastName);
        EffectFile original = EffectDocument.Read(text);
        VariationMaker maker = new(text, original.Style, NothingKept);
        Dictionary<string, Amount> before = EffectNumber.List(text, original.Style).ToDictionary(number => number.Place, number => number.Amount);
        string changed = maker.Make(3, new VariationWishes(1f, changesNumbers, changesTimes, changesColors));

        string[] different =
        [
            .. EffectNumber.List(changed, original.Style).Where(number => number.Amount != before[number.Place]).Select(number => number.Name).Distinct(),
        ];

        Assert.Equal(changesColors, !original.Colors.SequenceEqual(EffectDocument.Read(changed).Colors));
        Assert.Equal(changesNumbers || changesTimes, different.Length > 0);
        Assert.All(different, name => Assert.Equal(changesTimes, name is "start" or "life" or "seconds" or "repeatAfter" or "burstAfter"));
    }

    [Fact]
    public void InAnotherStyleOnlyThatStyleChanges()
    {
        string text = Read(BlastName);
        VariationMaker maker = new(text, ArtStyleName.PixelArt, NothingKept);

        EffectFile file = EffectDocument.Read(maker.Make(5, ALot with { ChangesColors = false }));

        Assert.Equal(string.Join('\n', EffectDocument.Read(text).Parts!), string.Join('\n', file.Parts!));
        Assert.NotEmpty(file.Styles!["pixelArt"]);
    }

    [Fact]
    public void AClickMakesOneTheCurrentVersionAndUndoGoesBack()
    {
        using HeadlessGame<EffectsEditor> editor =
            HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1440, 860));
        EditorHand hand = new(editor);
        editor.Game.Open(editor.Game.Library.Find(BlastName)!);
        hand.Play("wait 2 steps");
        string original = hand.Document.History.Current;
        hand.GoTo(EditingWay.Variations);
        Variations variations = editor.Game.EffectPage.Variations;
        string[] first = [.. variations.Texts];
        Assert.Equal(Variations.Count, first.Distinct().Count());

        hand.Click("Variation 5");
        Assert.Equal(first[4], hand.Document.History.Current);

        // The nine stay until somebody wants others, which then go on from the chosen one.
        Assert.Equal(first, variations.Texts);
        hand.Click("Nine others");
        Assert.Empty(first.Intersect(variations.Texts));
        hand.Click("The nine before");
        Assert.Equal(first, variations.Texts);

        hand.Click("Undo");
        Assert.Equal(original, hand.Document.History.Current);
        hand.Click("Redo");
        Assert.Equal(first[4], hand.Document.History.Current);
    }

    private static string Read(string name)
    {
        return EffectEdits.ToText(Library.ReadBytes(name));
    }

    private static EffectPart FindPart(EffectFile file, string id)
    {
        return file.Parts!.First(part => part.Id == id);
    }

    /// <summary>Counts how many things there can be at once, counting what bursts out of others.</summary>
    private static float CountThings(EffectFile file)
    {
        FlyingPart[] flying = [.. (file.Parts ?? []).OfType<FlyingPart>()];
        return flying.Sum(part => CountOf(part) * CountSources(part.Id));

        static float CountOf(FlyingPart part)
        {
            return part.Count?.To ?? (part.PerSecond!.Value.To * part.Life.To);
        }

        float CountSources(string id)
        {
            FlyingPart[] sources = [.. flying.Where(part => part.BurstInto?.Contains(id) ?? false)];
            return sources.Length == 0 ? 1f : sources.Sum(source => CountOf(source) * CountSources(source.Id));
        }
    }

    private static string DescribeWhatStays(EffectFile file)
    {
        IEnumerable<string> parts = (file.Parts ?? []).Select(part => $"{part.GetType().Name} {part.Id} {part.StartWith} {part.StartAfter} {part.IsOff}");
        IEnumerable<string> controls = (file.Controls ?? []).Select(control => $"{control.Name} {control.About} {control.Value} {string.Join(' ', control.Changes)}");
        return string.Join('\n', [file.Name, file.About, file.Group, .. file.Colors.Keys, .. parts, .. controls]);
    }
}
