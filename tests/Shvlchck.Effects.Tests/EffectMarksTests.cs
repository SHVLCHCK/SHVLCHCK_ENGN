// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Core.Data;
using Shvlchck.Graphics;

namespace Shvlchck.Effects.Tests;

/// <summary>Marks from files: in the ground, in snow, in grass and in fog.</summary>
public sealed class EffectMarksTests
{
    private const string Head = """
        "formatVersion": 1, "name": "Test", "about": "A test.", "theme": "natureAndGround", "group": "Footprints", "tags": ["test"], "style": "realistic", "views": ["3d"],
        "colors": { "a": "#806040" },
        """;
    private const string Earth = "\"material\": { \"color\": \"a\", \"roughness\": 0.9 }";
    private const string Snow = "\"weather\": { \"kind\": \"snow\", \"amount\": 0.3, \"coverColor\": \"a\" }";
    private const string Lawn = "\"grass\": { \"rootColor\": \"a\", \"tipColor\": \"a\", \"height\": 0.4, \"width\": 0.03 }";
    private const string Fog = "\"sky\": { \"hour\": 8, \"groundFog\": 0.8, \"fogColor\": \"a\" }";

    [Theory]
    [InlineData(Earth)]
    [InlineData(Snow)]
    public void MarksInTheGroundAreAsTheFileSays(string family)
    {
        EffectMarks marks = Read(family, "\"shape\": \"foot\", \"width\": 0.12, \"depth\": 0.08, \"edge\": 0.5, \"seconds\": 40");
        GroundMemory memory = new();
        marks.SetUp(memory);

        Assert.Equal(0.08f, memory.MostDepth);
        Assert.Equal(0.5f, memory.Edge);
        Assert.Equal(40f, memory.SecondsToFill);
        Assert.Equal(20f, memory.SecondsToRise);

        // The foot stands at the second place and points away from the first one.
        marks.Press(memory, new Vector2(0f, -1f), Vector2.Zero);
        Assert.InRange(memory.Find(new Vector2(0f, 0.06f)).Depth, 0.07f, 0.08f);
        Assert.True(memory.Find(new Vector2(0f, 0.13f)).Depth > 0f);
        Assert.Equal(0f, memory.Find(new Vector2(0.13f, 0f)).Depth);
        Assert.Equal(0f, memory.Find(new Vector2(0f, -1f)).Depth);
    }

    [Fact]
    public void AWheelLeavesATrack()
    {
        EffectMarks marks = Read(Earth, "\"shape\": \"wheel\", \"width\": 0.2");
        GroundMemory memory = new();
        marks.SetUp(memory);
        marks.Press(memory, new Vector2(-1f, 0f), new Vector2(1f, 0f), rolled: 3f);

        Assert.Equal(0.05f, memory.MostDepth);
        Assert.Null(memory.SecondsToFill);
        Assert.True(memory.Find(new Vector2(-0.8f, 0f)).Depth > 0.03f);
        Assert.True(memory.Find(new Vector2(0.8f, 0f)).Depth > 0.03f);
        Assert.Equal(0f, memory.Find(new Vector2(0f, 0.15f)).Depth);
    }

    [Fact]
    public void InGrassOnlyTheBladesLieDown()
    {
        EffectMarks marks = Read(Lawn, "\"shape\": \"round\", \"width\": 0.6, \"flatness\": 0.8, \"seconds\": 15");
        GroundMemory memory = new() { MostDepth = 0.3f };
        marks.SetUp(memory);
        marks.Press(memory, new Vector2(-1f, 0f), new Vector2(1f, 0f));

        Assert.Equal(15f, memory.SecondsToRise);
        Assert.Equal(0.3f, memory.MostDepth);
        Assert.Null(memory.SecondsToFill);
        Assert.Equal(0f, memory.Find(Vector2.Zero).Depth);
        Assert.Equal(0.8f, memory.Find(Vector2.Zero).Trodden.Length(), 0.01f);
    }

    [Theory]
    [InlineData("", 6f)]
    [InlineData(", \"seconds\": 9", 9f)]
    public void FogOpens(string more, float seconds)
    {
        EffectMarks marks = Read(Fog, "\"shape\": \"foot\", \"width\": 1.6" + more);
        GroundMemory memory = new();
        marks.SetUp(memory);
        marks.Stir(memory, Vector2.Zero, Vector2.UnitX);

        Assert.True(marks.IsInFog);
        Assert.Equal(seconds, memory.SecondsToClose);
        Assert.True(memory.Find(Vector2.Zero).Stirred > 0.9f);
        Assert.Equal(0f, memory.Find(new Vector2(1f, 0f)).Stirred);
    }

    [Theory]
    [InlineData(Earth, "\"shape\": \"foot\", \"width\": 0.1, \"flatness\": 1", "marks.flatness")]
    [InlineData(Lawn, "\"shape\": \"foot\", \"width\": 0.1, \"depth\": 0.1", "marks.depth")]
    [InlineData(Fog, "\"shape\": \"foot\", \"width\": 0.1, \"edge\": 0.1", "marks.edge")]
    [InlineData("\"sky\": { \"hour\": 8 }", "\"shape\": \"foot\", \"width\": 0.1", "marks")]
    [InlineData("\"weather\": { \"kind\": \"rain\", \"amount\": 1 }", "\"shape\": \"foot\", \"width\": 0.1", "marks")]
    [InlineData("\"material\": { \"color\": \"a\", \"roughness\": 0.1, \"clearness\": 0.9 }", "\"shape\": \"foot\", \"width\": 0.1", "marks")]
    [InlineData(Earth, "\"shape\": \"foot\"", "marks.width")]
    [InlineData(Earth, "\"shape\": \"paw\", \"width\": 0.1", "marks.shape")]
    public void AValueThatChangesNothingIsFound(string family, string values, string expected)
    {
        Assert.Contains("'" + expected + "'", FindMistakes(CreateText(family, values)), StringComparison.Ordinal);
    }

    [Fact]
    public void MarksAloneAreNoEffect()
    {
        Assert.Contains("does not say what the effect does", FindMistakes("{ " + Head + " \"marks\": { \"shape\": \"foot\", \"width\": 0.1 } }"), StringComparison.Ordinal);
    }

    [Fact]
    public void AControlCanChangeMarks()
    {
        string controls = "\"controls\": [{ \"name\": \"Depth\", \"about\": \"How deep.\", \"value\": 2, \"changes\": [\"marks.depth\"] }], ";
        byte[] contents = Encoding.UTF8.GetBytes(CreateText(controls + Earth, "\"shape\": \"foot\", \"width\": 0.1, \"depth\": 0.04"));

        Assert.Equal(0.08f, new EffectMarks(EffectReader.Read(contents, "test.json", ArtStyleName.Realistic)).Depth, 0.0001f);
        Assert.Contains(EffectNumber.List(Encoding.UTF8.GetString(contents), ArtStyleName.Realistic), number => number.Place == "marks.depth");
    }

    private static EffectMarks Read(string family, string values)
    {
        return new EffectMarks(EffectReader.Read(Encoding.UTF8.GetBytes(CreateText(family, values)), "test.json", ArtStyleName.Realistic));
    }

    private static string CreateText(string family, string values)
    {
        return "{ " + Head + family + ", \"marks\": { " + values + " } }";
    }

    private static string FindMistakes(string text)
    {
        IReadOnlyList<DataProblem> problems = EffectChecker.Check(Encoding.UTF8.GetBytes(text), "test.json", otherFiles: null);
        return string.Join('\n', problems.Select(problem => problem.Message));
    }
}
