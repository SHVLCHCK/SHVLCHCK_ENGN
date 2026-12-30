// 261229_code
// 261228_documentation
using System.Text;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

/// <summary>Adds, removes and connects parts in the text of an effect.</summary>
public sealed class PartEditsTests
{
    private const string Rocket = """
        { "id": "rocket", "kind": "particles", "picture": "disk", "color": "hot", "count": 1, "life": 1, "size": 0.2, "burstInto": ["stars"] },
        { "id": "stars", "kind": "particles", "picture": "disk", "color": "hot", "count": 10, "life": 1, "size": 0.2 },
        { "id": "tail", "kind": "ribbon", "behind": "rocket", "color": "hot", "width": 0.1, "life": 0.3 }
        """;

    private static readonly string LibraryFolder = Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data");

    public static TheoryData<string> EffectsWithParts => [.. Directory
        .EnumerateFiles(Path.Combine(LibraryFolder, "effects"), "*.json", SearchOption.AllDirectories)
        .Where(path => EffectText.ReadAsWritten(File.ReadAllBytes(path)).Parts is not null)
        .Select(path => Path.GetRelativePath(LibraryFolder, path).Replace('\\', '/'))
        .Order(StringComparer.Ordinal)];

    [Theory]
    [InlineData("Big smoke", "bigSmoke")]
    [InlineData("  3 Ärger & more!", "argerMore")]
    [InlineData("!!!", "part")]
    [InlineData("Smoke", "smoke2")]
    [InlineData("mood", "mood2")]
    public void AnIdIsPlainAndFree(string name, string expected)
    {
        Assert.Equal(expected, PartEdits.CreateId(name, ["smoke"]));
    }

    [Fact]
    public void ARemovedPartLeavesNothingBehind()
    {
        string text = EffectSamples.Write(
            $"{EffectSamples.Sparks}, " + """{ "id": "ring", "kind": "shape", "form": "ring", "color": "cold", "size": 1, "seconds": 1 }""",
            """
            "controls": [ { "name": "Ring", "about": "A.", "changes": ["ring.size"] }, { "name": "Both", "about": "B.", "changes": ["ring.size", "sparks.count"] } ],
            "styles": { "cartoon": { "ring.size": 2 } },
            """).Replace("\"hot\": \"#ffaa00\"", "\"hot\": \"#ffaa00\", \"cold\": \"#0000ff\"");
        AssertIsRight(text);

        EffectFile file = Read(PartEdits.Remove(text, "ring"));

        Assert.Equal(["sparks"], file.Parts!.Select(part => part.Id));
        Assert.Equal(["hot"], file.Colors.Keys);
        Assert.Equal(["sparks.count"], Assert.Single(file.Controls!).Changes);
        Assert.Null(file.Styles);
    }

    [Fact]
    public void WhatWaitedForARemovedPartKeepsItsMoment()
    {
        string text = EffectSamples.Write("""
            { "id": "first", "kind": "particles", "picture": "disk", "color": "hot", "start": 0.5, "count": 1, "life": 2, "size": 0.2 },
            { "id": "second", "kind": "particles", "picture": "disk", "color": "hot", "startAfter": "first", "start": [0.1, 0.3], "count": 1, "life": 1, "size": 0.2 }
            """);

        EffectPart left = Assert.Single(Read(PartEdits.Remove(text, "first")).Parts!);

        Assert.Null(left.StartAfter);
        Assert.Equal(2.6f, left.Start!.Value.From, 0.001f);
        Assert.Equal(2.8f, left.Start!.Value.To, 0.001f);
    }

    [Fact]
    public void ARibbonGoesWithItsCarrierAndTargetsBeginByThemselves()
    {
        EffectPart left = Assert.Single(Read(PartEdits.Remove(EffectSamples.Write(Rocket), "rocket")).Parts!);

        Assert.Equal("stars", left.Id);
        Assert.Equal(1f, left.Start!.Value.From, 0.001f);
    }

    [Fact]
    public void ANewNameIsUsedEverywhere()
    {
        string text = EffectSamples.Write(Rocket, """
            "controls": [ { "name": "A", "about": "A.", "changes": ["rocket.size"] } ], "styles": { "cartoon": { "rocket.size": 1 } },
            """);

        string changed = PartEdits.Rename(text, "rocket", "Big rocket", out string id);

        Assert.Equal("bigRocket", id);
        Assert.Equal(text.Replace("\"rocket", "\"bigRocket"), changed);
        Assert.Equal(changed, PartEdits.Rename(changed, id, "Big rocket", out _));
    }

    [Fact]
    public void ACopyIsWhereTheOriginalIs()
    {
        string text = EffectSamples.Write(Rocket, """
            "controls": [ { "name": "A", "about": "A.", "changes": ["stars.size"] } ], "styles": { "cartoon": { "stars.size": 1 } },
            """);

        string changed = PartEdits.Copy(text, "stars", out string id);
        EffectFile file = Read(changed);

        AssertIsRight(changed);
        Assert.Equal("stars2", id);
        Assert.Equal(["stars", "stars2"], ((FlyingPart)file.Parts![0]).BurstInto);
        Assert.Equal(["stars.size", "stars2.size"], file.Controls![0].Changes);
        Assert.Equal(2, file.Styles!["cartoon"].Count);
        Assert.Equal(["hot"], file.Colors.Keys);
    }

    [Fact]
    public void PartsOfAnotherEffectBringTheirColorsAndWhatBelongsToThem()
    {
        string target = EffectSamples.Write(EffectSamples.Sparks);
        string source = EffectSamples.Write(Rocket).Replace("#ffaa00", "#123456");

        string changed = PartEdits.Add(target, PartSet.Take(source, ArtStyleName.Realistic, "rocket"), out string id);
        EffectFile file = Read(changed);

        AssertIsRight(changed);
        Assert.Equal("rocket", id);
        Assert.Equal(["sparks", "rocket", "stars", "tail"], file.Parts!.Select(part => part.Id));
        Assert.Equal(["hot", "hot2"], file.Colors.Keys);
        Assert.Equal("hot2", ((FlyingPart)file.Parts![1]).Color);

        // The same color is not there twice.
        string again = PartEdits.Add(changed, PartSet.Take(changed, ArtStyleName.Realistic, "stars"), out _);
        Assert.Equal(2, Read(again).Colors.Count);
    }

    [Fact]
    public void AnEffectCanBeginEmpty()
    {
        string empty = EffectSamples.Write("").Replace("\r", "");

        string changed = PartEdits.Add(empty, PartSet.Take(EffectSamples.Write(Rocket), ArtStyleName.Realistic), out _);

        AssertIsRight(changed);
        Assert.Contains("\n    { \"id\": \"rocket\"", changed);
    }

    [Theory]
    [InlineData((int)PartFlow.AllAtOnce)]
    [InlineData((int)PartFlow.OneAfterTheOther)]
    [InlineData((int)PartFlow.StreamForAWhile)]
    [InlineData((int)PartFlow.StreamUntilTheEnd)]
    public void ThingsCanComeInEveryWay(int chosen)
    {
        string text = EffectSamples.Write(EffectSamples.Sparks, """
            "controls": [ { "name": "A", "about": "A.", "changes": ["sparks.count"] } ],
            """);

        string changed = PartEdits.SetFlow(text, "sparks", (PartFlow)chosen);
        FlyingPart part = (FlyingPart)Read(changed).Parts![0];

        AssertIsRight(changed);
        Assert.Equal((PartFlow)chosen, PartEdits.GetFlow(part));
        Assert.Equal(10f, (part.Count ?? part.PerSecond)!.Value.From);
        Assert.Equal(part.Count is null ? "sparks.perSecond" : "sparks.count", Read(changed).Controls![0].Changes[0]);
    }

    [Fact]
    public void ATargetGetsACertainSizeAndAnEnd()
    {
        string text = EffectSamples.Write($$"""
            {{EffectSamples.Sparks}}, {{EffectSamples.Smoke}},
            { "id": "lamp", "kind": "lamp", "color": "hot", "strength": 1, "reach": 2, "startWith": "smoke" },
            { "id": "tail", "kind": "ribbon", "color": "hot", "width": 0.1, "life": 0.3 }
            """);
        Assert.Equal(["smoke", "lamp"], PartEdits.FindPossibleTargets(Read(text).Parts!, "sparks"));

        text = PartEdits.SetTarget(PartEdits.SetTarget(text, "sparks", "lamp", true), "sparks", "smoke", true);

        AssertIsRight(text);
        Assert.Equal(["lamp", "smoke"], ((FlyingPart)Read(text).Parts![0]).BurstInto);
        AssertIsRight(PartEdits.SetTarget(PartEdits.SetTarget(text, "sparks", "lamp", false), "sparks", "smoke", false));
    }

    [Fact]
    public void AValueComesAndGoesWithWhatItNeeds()
    {
        string text = EffectSamples.Write(
            """{ "id": "smoke", "kind": "puffs", "color": "hot", "count": 3, "life": 1, "size": 1 }""");

        string added = PartEdits.AddValue(text, "smoke", "hotColor");
        AssertIsRight(added);
        PuffsPart part = (PuffsPart)Read(added).Parts![0];
        Assert.NotNull(part.Heat);
        Assert.NotNull(part.GlowColor);

        string removed = PartEdits.RemoveValue(added, "smoke", "heat");
        Assert.Null(((PuffsPart)Read(removed).Parts![0]).HotColor);
        Assert.Equal(["hot"], Read(removed).Colors.Keys);
    }

    [Fact]
    public void AColorIsRenamedAndDivided()
    {
        string text = EffectSamples.Write($"{EffectSamples.Sparks}, {EffectSamples.Smoke}");

        string own = PartEdits.AddColor(text, "smoke", "color");
        Assert.Equal(["hot", "hot2"], Read(own).Colors.Keys);
        Assert.Equal(Read(own).Colors["hot"], Read(own).Colors["hot2"]);

        string renamed = PartEdits.RenameColor(own, "hot2", "Dark gray");
        AssertIsRight(renamed);
        Assert.Equal("darkGray", ((FlyingPart)Read(renamed).Parts![1]).Color);

        // The last use is gone, and so is the color.
        Assert.Equal(text, PartEdits.SetColor(renamed, "smoke", "color", "hot"));
    }

    [Fact]
    public void AControlIsMadeAndRemoved()
    {
        string text = EffectSamples.Write(EffectSamples.Sparks);

        string changed = PartEdits.AddControl(text, "How \"many\"", "More sparks.", "sparks.count");
        changed = PartEdits.SetChange(changed, 0, "sparks.size", true);
        changed = EffectEdits.SetControl(PartEdits.SetControlMost(changed, 0, 4f), 0, 3f);
        changed = PartEdits.SetControlMost(changed, 0, 2f);

        AssertIsRight(changed);
        EffectControl control = Assert.Single(Read(changed).Controls!);
        Assert.Equal(("How \"many\"", 2f, 2f), (control.Name, control.Most, control.Value));
        Assert.Equal(["sparks.count", "sparks.size"], control.Changes);
        Assert.Null(Read(PartEdits.RemoveControl(changed, 0)).Controls);
    }

    [Fact]
    public void ACircleIsNotOffered()
    {
        IReadOnlyList<EffectPart> parts = Read(EffectSamples.Write("""
            { "id": "a", "kind": "particles", "picture": "disk", "color": "hot", "count": 1, "life": 1, "size": 1 },
            { "id": "b", "kind": "particles", "picture": "disk", "color": "hot", "count": 1, "life": 1, "size": 1, "startWith": "a" },
            { "id": "c", "kind": "particles", "picture": "disk", "color": "hot", "perSecond": 1, "life": 1, "size": 1 },
            { "id": "d", "kind": "particles", "picture": "disk", "color": "hot", "perSecond": 1, "life": 1, "size": 1 }
            """)).Parts!;

        Assert.DoesNotContain(PartEdits.FindPossibleStarts(parts, "a"), start => start.Awaited == "b");
        Assert.Contains(new PartStart("a", true), PartEdits.FindPossibleStarts(parts, "b"));

        // Both would only end with the effect, and so the second one never.
        Assert.DoesNotContain(new PartStart("d", true), PartEdits.FindPossibleStarts(parts, "c"));
        Assert.Contains(new PartStart("d", false), PartEdits.FindPossibleStarts(parts, "c"));
    }

    /// <summary>Whatever somebody does, and in whatever order, the file stays right and can be played.</summary>
    [Theory]
    [MemberData(nameof(EffectsWithParts))]
    public void AnyOrderOfChangesLeavesTheFileRight(string name)
    {
        string text = EffectEdits.ToText(File.ReadAllBytes(Path.Combine(LibraryFolder, name)));
        RandomNumbers random = new(7);
        GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
        bool hasWords = Read(text).Parts?.Any(part => part is WordPart) ?? false;
        EffectPlayer player = new(graphics, ParticleView.Space, mostThings: 500) { WordFont = hasWords ? EffectSamples.LoadFont(graphics) : null };

        for (int change = 0; change < 60; change++)
        {
            string before = text;
            (string action, text) = ChangeSomething(text, random);
            string[] mistakes =
            [
                .. EffectChecker.Check(Encoding.UTF8.GetBytes(text), name, otherFiles: null)
                    .Select(problem => problem.Message)
                    .Where(message => !IsAllowed(message)),
            ];
            Assert.True(mistakes.Length == 0, $"{action}: {string.Join('\n', mistakes)}\n{before}\nbecame\n{text}");

            if (Read(text).Parts!.Count > 0)
            {
                player.Clear();
                player.Start(new Effect(EffectText.Adjust(Encoding.UTF8.GetBytes(text), ArtStyleName.Realistic), ArtStyle.Realistic), default, chance: 1);
                player.Step(0.1f);
            }
        }
    }

    /// <summary>An editor can say these three, because only a person can decide what to do about them.</summary>
    private static bool IsAllowed(string message)
    {
        return message.Contains("flashes", StringComparison.Ordinal)
            || message.Contains("switched off", StringComparison.Ordinal)
            || message.Contains("has 0 parts", StringComparison.Ordinal);
    }

    private static (string Action, string Text) ChangeSomething(string text, RandomNumbers random)
    {
        EffectFile file = Read(text);
        IReadOnlyList<EffectPart> parts = file.Parts!;

        if (parts.Count == 0)
        {
            return ("add", PartEdits.Add(text, PartSet.Take(EffectSamples.Write(Rocket), file.Style), out _));
        }

        string id = Choose(parts, random).Id;
        JsonObject part = EffectText.Parse(Encoding.UTF8.GetBytes(text))["parts"]!.AsArray()
            .First(other => other!["id"]!.GetValue<string>() == id)!.AsObject();
        bool isTarget = EffectTimes.IsBurstTarget(parts, id);
        IReadOnlyList<PartValue> values = PartValues.List(part);
        PartValue value = Choose(values, random);
        IReadOnlyList<PartStart> starts = PartEdits.FindPossibleStarts(parts, id);
        IReadOnlyList<string> targets = PartEdits.FindPossibleTargets(parts, id);
        IReadOnlyList<EffectNumber> numbers = EffectNumber.List(text, file.Style);
        string place = Choose([.. numbers.Where(number => number.Amount is { From: not 0f })], random).Place;

        return random.NextInteger(0, 13) switch
        {
            0 => ($"remove {id}", PartEdits.Remove(text, id)),
            1 when parts.Count < EffectChecker.MostParts => ($"copy {id}", PartEdits.Copy(text, id, out _)),
            2 => ($"rename {id}", PartEdits.Rename(text, id, "Something new", out _)),
            3 => ("swap", PartEdits.Swap(text, id, Choose(parts, random).Id)),
            4 => ("off", PartEdits.SetOff(text, id, random.NextBool())),
            5 when starts.Count > 1 => ($"start {id}", PartEdits.SetStart(text, id, Choose(starts, random))),
            6 when targets.Count > 0 => ($"burst {id}", PartEdits.SetTarget(text, id, Choose(targets, random), random.NextBool(0.7f))),
            7 when PartValues.CanAdd(part, value.Name, isTarget) => ($"add {id}.{value.Name}", PartEdits.AddValue(text, id, value.Name)),
            8 when PartValues.CanRemove(part, value.Name, isTarget) => ($"take {id}.{value.Name}", PartEdits.RemoveValue(text, id, value.Name)),
            9 when parts.First(other => other.Id == id) is FlyingPart && !isTarget =>
                ($"flow {id}", PartEdits.SetFlow(text, id, (PartFlow)random.NextInteger(0, 3))),
            10 when parts.First(other => other.Id == id) is RibbonPart && PartEdits.FindPossibleCarriers(parts, id) is { Count: > 0 } carriers =>
                ($"carrier {id}", PartEdits.SetCarrier(text, id, random.NextBool() ? null : Choose(carriers, random))),
            11 when (file.Controls?.Count ?? 0) < EffectChecker.MostControls => ("control", PartEdits.AddControl(text, "New", "New.", place)),
            11 => ("remove control", PartEdits.RemoveControl(text, 0)),
            12 when parts.Count < EffectChecker.MostParts - 6 => ("take", PartEdits.Add(text, PartSet.Take(text, file.Style, id), out _)),
            13 when value.Value is not null && PartValues.IsColor(value.Name) => ($"color {id}", PartEdits.AddColor(text, id, value.Name)),
            _ => ("nothing", text),
        };
    }

    private static T Choose<T>(IReadOnlyList<T> all, RandomNumbers random)
    {
        return random.Pick(all);
    }

    internal static void AssertIsRight(string text)
    {
        Assert.Empty(EffectChecker.Check(Encoding.UTF8.GetBytes(text), "test.json", otherFiles: null));
    }

    private static EffectFile Read(string text)
    {
        return EffectText.ReadAsWritten(Encoding.UTF8.GetBytes(text));
    }
}
