// 261229_code
// 261229_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

/// <summary>A material from a file: its values, its controls, its time and the mistakes that a file can have.</summary>
public sealed class EffectSurfaceTests
{
    private const string Gold = "effects/materials/gold.json";
    private const string Lava = "\"roughness\": 0.7, \"pattern\": \"lava\", \"patternColor\": \"second\", \"glowStrength\": 5, \"glowColor\": \"second\"";

    private readonly GameData library = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));

    public static TheoryData<SurfacePattern> Patterns => [.. Enum.GetValues<SurfacePattern>()];

    [Fact]
    public void WhatTheFileDoesNotSayIsAsUsual()
    {
        Material material = Create("\"roughness\": 0.3").Material;
        Material usual = new();

        Assert.Equal((new Color(1f, 0f, 0f), 0.3f), (material.Color, material.Roughness));
        Assert.Equal(
            (usual.Metalness, usual.Coat, usual.Pattern, usual.PatternStrength, usual.PatternSize, usual.Bumps, usual.Wetness),
            (material.Metalness, material.Coat, material.Pattern, material.PatternStrength, material.PatternSize, material.Bumps, material.Wetness));
        Assert.Equal(
            (usual.GlowStrength, usual.Clearness, usual.Thickness, usual.Bending, usual.IsPatternInWorld),
            (material.GlowStrength, material.Clearness, material.Thickness, material.Bending, material.IsPatternInWorld));
    }

    [Fact]
    public void EveryValueOfTheFileIsUsed()
    {
        Material solid = Create(
            "\"roughness\": 0.3, \"metalness\": 0.4, \"coat\": 0.5, \"pattern\": \"cracks\", \"patternColor\": \"second\", \"patternStrength\": 0.6, "
            + "\"patternSize\": 0.7, \"bumps\": 0.8, \"wetness\": 0.9, \"glowStrength\": 7, \"glowColor\": \"second\"").Material;
        Material glass = Create("\"roughness\": 0, \"clearness\": 0.9, \"thickness\": 2, \"bending\": 1.5").Material;

        Assert.Equal((0.3f, 0.4f, 0.5f, 0.6f), (solid.Roughness, solid.Metalness, solid.Coat, solid.PatternStrength));
        Assert.Equal((0.7f, 0.8f, 0.9f, 7f), (solid.PatternSize, solid.Bumps, solid.Wetness, solid.GlowStrength));
        Assert.Equal((MaterialPattern.Cracks, new Color(0f, 0f, 1f), new Color(0f, 0f, 1f)), (solid.Pattern, solid.PatternColor, solid.GlowColor));
        Assert.Equal((0.9f, 2f, 1.5f), (glass.Clearness, glass.Thickness, glass.Bending));
    }

    /// <summary>The check of files does not know the engine, so it has the names of the patterns a second time.</summary>
    [Theory]
    [MemberData(nameof(Patterns))]
    public void EveryPatternOfAFileIsOneOfTheEngine(SurfacePattern pattern)
    {
        Assert.Equal(pattern.ToString(), EffectSurface.FindPattern(pattern).ToString());
    }

    [Fact]
    public void AFileCanHaveEveryPatternOfTheEngine()
    {
        Assert.Equal(
            Enum.GetNames<MaterialPattern>().Where(name => name != nameof(MaterialPattern.Plain)).Order(), Enum.GetNames<SurfacePattern>().Order());
    }

    [Fact]
    public void SizeAndStrengthChangeThePattern()
    {
        const string Values = "\"roughness\": 0.8, \"pattern\": \"stone\", \"patternColor\": \"second\", \"patternStrength\": 0.4, \"patternSize\": 0.3, \"bumps\": 1";
        Material material = Create(Values, "\"size\": 2, \"strength\": 0.5,").Material;

        Assert.Equal(0.6f, material.PatternSize, 4);
        Assert.Equal(0.2f, material.PatternStrength, 4);
        Assert.Equal(0.5f, material.Bumps, 4);
    }

    [Fact]
    public void AControlCannotMakeSomethingImpossible()
    {
        const string Values = "\"roughness\": 0.8, \"metalness\": 0.9, \"pattern\": \"stone\", \"patternColor\": \"second\", \"patternStrength\": 1, \"patternSize\": 0.3, \"wetness\": 1";
        const string Changes = "\"material.roughness\", \"material.metalness\", \"material.patternStrength\", \"material.wetness\"";

        Material most = Create(Values, WriteControl(Changes, 10f)).Material;
        Material least = Create(Values, WriteControl("\"material.patternSize\"", 0f)).Material;

        Assert.Equal((1f, 1f, 1f, 1f), (most.Roughness, most.Metalness, most.PatternStrength, most.Wetness));
        Assert.True(least.PatternSize > 0f);
    }

    [Fact]
    public void OnlyThePatternOfAFloorStaysInTheWorld()
    {
        const string Values = "\"roughness\": 0.8, \"pattern\": \"grass\", \"patternColor\": \"second\"";

        Assert.True(Create(Values, "\"spot\": \"floor\",").Material.IsPatternInWorld);
        Assert.False(Create(Values, "\"spot\": \"thing\",").Material.IsPatternInWorld);
    }

    [Fact]
    public void LavaMovesAsFastAsTheFileSays()
    {
        EffectSurface usual = Create(Lava);
        EffectSurface quick = Create(Lava + ", \"flowSpeed\": 3", "\"speed\": 2,");

        usual.Step(0.5f);
        quick.Step(0.5f);

        Assert.Equal(0.5f, usual.Material.Seconds, 4);
        Assert.Equal(3f, quick.Material.Seconds, 4);
        Assert.Equal(3d, quick.Seconds, 4);
    }

    [Fact]
    public void AStepMakesNoGarbage()
    {
        EffectSurface lava = Create(Lava);
        lava.Step(0.1f);

        long before = GC.GetAllocatedBytesForCurrentThread();
        lava.Step(0.1f);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void AMaterialIsReadOnlyFromAMaterial()
    {
        Assert.Equal("Gold", EffectSurface.Read(library, Gold).Name);

        ShvlchckException exception = Assert.Throws<ShvlchckException>(() => EffectWater.Read(library, Gold));
        Assert.EndsWith("This is a material. Read it with EffectSurface.Read.", exception.Message);
        Assert.Throws<ShvlchckException>(() => EffectSurface.Read(library, "effects/water/puddle.json"));
    }

    [Theory]
    [InlineData("\"pattern\": \"stone\"", "", "'material.pattern' needs 'patternColor', which is the name of one of the 'colors'.")]
    [InlineData("\"glowStrength\": 2", "", "'material.glowStrength' needs 'glowColor', which is the name of one of the 'colors'.")]
    [InlineData("\"patternColor\": \"second\"", "", "'material.patternColor' changes nothing without 'pattern'. Remove it, or add that.")]
    [InlineData("\"patternStrength\": 0.5", "", "'material.patternStrength' changes nothing without 'pattern'. Remove it, or add that.")]
    [InlineData("\"patternSize\": 0.5", "", "'material.patternSize' changes nothing without 'pattern' or 'bumps'. Remove it, or add that.")]
    [InlineData("\"flowSpeed\": 2", "", "'material.flowSpeed' changes nothing without the pattern \"lava\". Remove it, or add that.")]
    [InlineData("\"thickness\": 2", "", "'material.thickness' changes nothing without 'clearness'. Remove it, or add that.")]
    [InlineData("\"bending\": 2", "", "'material.bending' changes nothing without 'clearness'. Remove it, or add that.")]
    [InlineData("\"coat\": 1", "\"size\": 2,", "'size' changes nothing in this effect. Remove it.")]
    [InlineData("\"coat\": 1", "\"strength\": 2,", "'strength' changes nothing in this effect. Remove it.")]
    [InlineData("\"bumps\": 1", "\"speed\": 2,", "'speed' changes nothing in this effect. Remove it.")]
    public void AValueThatChangesNothingIsAMistake(string value, string multipliers, string expected)
    {
        Assert.Contains(FindMistakes($"\"roughness\": 0.5, {value}", multipliers), mistake => mistake.EndsWith(expected, StringComparison.Ordinal));
    }

    [Fact]
    public void AMaterialIsOnlyForAWorldWithDepth()
    {
        string json = Write("\"roughness\": 0.5, \"pattern\": \"stone\", \"patternColor\": \"second\"", "").Replace("[\"3d\"]", "[\"2d\", \"3d\"]", StringComparison.Ordinal);

        Assert.Contains("A material is only for a world with depth.", EffectSamples.FindMistake(json), StringComparison.Ordinal);
    }

    private static string WriteControl(string changes, float value)
    {
        return FormattableString.Invariant($$"""
            "controls": [{ "name": "All", "about": "Changes much.", "value": {{value}}, "most": 10, "changes": [{{changes}}] }],
            """);
    }

    private static EffectSurface Create(string values, string others = "")
    {
        return new EffectSurface(EffectText.Adjust(Encoding.UTF8.GetBytes(Write(values, others)), ArtStyleName.Realistic));
    }

    private static string[] FindMistakes(string values, string others)
    {
        return [.. EffectChecker.Check(Encoding.UTF8.GetBytes(Write(values, others)), "test.json", otherFiles: null).Select(problem => problem.ToString()!)];
    }

    private static string Write(string values, string others)
    {
        return $$"""
            {
              "formatVersion": 1, "name": "Test", "about": "Test.", "theme": "materials", "group": "Test", "tags": ["test"],
              "views": ["3d"], "style": "realistic", "colors": { "first": "#ff0000", "second": "#0000ff" }, {{others}}
              "material": { "color": "first", {{values}} }
            }
            """;
    }
}
