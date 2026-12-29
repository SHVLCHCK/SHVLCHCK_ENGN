// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects.Tests;

/// <summary>Winds, dust and grass from files.</summary>
public sealed class EffectWindTests
{
    private const string Head = """
        "formatVersion": 1, "name": "Test", "about": "A test.", "theme": "weatherAndSky", "group": "Wind", "tags": ["test"], "style": "realistic", "views": ["3d"],
        """;
    private const string Sand = """ "colors": { "sand": "#c89a5a" }, """;

    [Fact]
    public void AWindIsAsTheFileSays()
    {
        EffectWind wind = new(Read("""{ HEAD "colors": {}, "wind": { "speed": 9, "degrees": 90, "gusts": 0.8, "gustSize": 20 } }"""));

        Assert.Equal(9f, wind.Wind.Speed);
        Assert.Equal(90f, wind.Wind.Degrees);
        Assert.Equal(0.8f, wind.Wind.Gusts);
        Assert.Equal(20f, wind.Wind.GustSize);
        Assert.Null(wind.Haze);
        Assert.Equal(-9f, wind.Wind.AverageVelocity.Z, 0.001f);
    }

    [Fact]
    public void AStormComesUpSlowlyWithItsDust()
    {
        EffectWind wind = new(Read($$"""{ HEAD {{Sand}} "wind": { "speed": 20, "haze": 0.9, "hazeColor": "sand", "hazeHalf": 6 } }"""));
        Assert.Equal(0.9f, wind.Haze!.MostHaze);
        Assert.Equal(6f, wind.Haze.HalfDistance);

        wind.Share = 0.5f;

        Assert.Equal(10f, wind.Wind.Speed);
        Assert.Equal(0.45f, wind.Haze.MostHaze, 0.0001f);
        Assert.Throws<ArgumentOutOfRangeException>(() => wind.Share = 1.1f);
    }

    [Fact]
    public void ItsGustsTravelWithEachStep()
    {
        EffectWind wind = new(Read("""{ HEAD "colors": {}, "wind": { "speed": 6, "gusts": 1 } }"""));
        float soon = wind.Wind.FindSpeed(new Vector3(3f, 0f, 2f), secondsFromNow: 1f);

        for (int step = 0; step < 60; step++)
        {
            wind.Step(1f / 60f);
        }

        Assert.Equal(soon, wind.Wind.FindSpeed(new Vector3(3f, 0f, 2f)), 0.001f);
    }

    [Theory]
    [InlineData("\"wind\": { \"speed\": 5, \"hazeHalf\": 5 }", "'wind.hazeHalf' changes nothing without 'haze'")]
    [InlineData("\"wind\": { \"speed\": 5, \"haze\": 0.5 }", "'wind.haze' needs 'hazeColor'")]
    [InlineData("\"size\": 2, \"wind\": { \"speed\": 5 }", "'size' changes nothing in this effect")]
    [InlineData("\"strength\": 2, \"wind\": { \"speed\": 5 }", "'strength' changes nothing in this effect")]
    [InlineData("\"grass\": { \"rootColor\": \"a\", \"tipColor\": \"a\", \"height\": 1, \"width\": 0.1, \"dryness\": 0.5 }", "'grass.dryness' needs 'dryColor'")]
    [InlineData("\"strength\": 2, \"grass\": { \"rootColor\": \"a\", \"tipColor\": \"a\", \"height\": 1, \"width\": 0.1 }", "'strength' changes nothing in this effect")]
    [InlineData("\"wind\": { \"speed\": 5 }, \"grass\": { \"rootColor\": \"a\", \"tipColor\": \"a\", \"height\": 1, \"width\": 0.1 }", "Only 'wind' and 'weather' can be together, and with 'parts'")]
    public void AMistakeSaysWhatToDo(string values, string expected)
    {
        string colors = values.Contains("rootColor", StringComparison.Ordinal) ? """{ "a": "#336622" }""" : "{}";
        string message = FindMistakes($$"""{ HEAD "colors": {{colors}}, {{values}} }""");
        Assert.Contains(expected, message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"wind\": { \"speed\": 5 }", "A wind without 'weather' is only for a world with depth")]
    [InlineData("\"grass\": { \"rootColor\": \"a\", \"tipColor\": \"a\", \"height\": 1, \"width\": 0.1 }", "Grass is only for a world with depth")]
    public void BothNeedAWorldWithDepth(string values, string expected)
    {
        string colors = values.Contains("rootColor", StringComparison.Ordinal) ? """{ "a": "#336622" }""" : "{}";
        string mistakes = FindMistakes(Complete("{ HEAD \"colors\": " + colors + ", " + values + " }").Replace("\"3d\"", "\"2d\", \"3d\"", StringComparison.Ordinal));
        Assert.Contains(expected, mistakes, StringComparison.Ordinal);
    }

    [Fact]
    public void GrassIsAsTheFileSays()
    {
        EffectGrass grass = new(Read("""
            { HEAD "colors": { "root": "#223311", "tip": "#88aa44", "dry": "#ccbb77" },
              "grass": { "rootColor": "root", "tipColor": "tip", "dryColor": "dry", "dryness": 0.6, "height": 0.8, "width": 0.03, "softness": 0.2, "reach": 50 } }
            """));

        Assert.Equal(0.6f, grass.Look.Dryness);
        Assert.Equal(0.8f, grass.Look.Height);
        Assert.Equal(0.03f, grass.Look.Width);
        Assert.Equal(0.2f, grass.Look.Softness);
        Assert.Equal(50f, grass.Look.Reach);
        Assert.Equal(1f, grass.Look.Amount);
        Assert.Equal(0.4f, grass.Look.Lean);
    }

    [Fact]
    public void AWindCanHavePartsThatFlyInIt()
    {
        EffectFile file = Read($$"""
            { HEAD {{Sand}}
              "parts": [{ "kind": "particles", "id": "sand", "picture": "disk", "color": "sand", "count": 5, "life": 2, "size": 0.1, "followsWind": 1 }],
              "wind": { "speed": 12 } }
            """);

        Assert.Single(new Effect(file, ArtStyle.Realistic).Parts);
        Assert.Equal(12f, new EffectWind(file).Wind.Speed);
    }

    [Fact]
    public void AWiderCircleNeedsACircle()
    {
        string message = FindMistakes($$"""
            { HEAD {{Sand}}
              "parts": [{ "kind": "particles", "id": "sand", "picture": "disk", "color": "sand", "count": 5, "life": 2, "size": 0.1, "circleWidening": 1 }] }
            """);
        Assert.Contains("'parts[0].circleWidening' changes nothing without 'circleDegrees'", message, StringComparison.Ordinal);
    }

    private static EffectFile Read(string text)
    {
        byte[] file = Encoding.UTF8.GetBytes(Complete(text));
        Assert.Empty(EffectChecker.Check(file, "wind.json", otherFiles: null).Select(problem => problem.Message));
        return EffectText.Adjust(file, ArtStyleName.Realistic);
    }

    private static string FindMistakes(string text)
    {
        return string.Join("\n", EffectChecker.Check(Encoding.UTF8.GetBytes(Complete(text)), "wind.json", otherFiles: null).Select(problem => problem.Message));
    }

    private static string Complete(string text)
    {
        return text.Replace("HEAD", Head, StringComparison.Ordinal);
    }
}
