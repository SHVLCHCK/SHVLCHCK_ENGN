// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Effects.Tests;

/// <summary>Water from a file: its look, its time and its rings.</summary>
public sealed class EffectWaterTests
{
    private const string Lake = "effects/water/mountain-lake.json";
    private const string Hit = "effects/hits/heavy-hit.json";
    private const float StepSeconds = 1f / 60f;

    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
    private readonly GameData library = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data"));

    [Fact]
    public void WhatTheFileDoesNotSayIsAsUsual()
    {
        WaterLook look = Create("\"clearDistance\": 2, \"rippleStrength\": 0.3").Look;
        WaterLook usual = new();

        Assert.Equal(2f, look.ClearDistance);
        Assert.Equal(0.3f, look.RippleStrength, 4);
        Assert.Equal(
            (usual.Mirror, usual.MirrorSize, usual.RippleSize, usual.RippleSpeed, usual.Gusts, usual.GustSize, usual.Bending, usual.ShoreDepth),
            (look.Mirror, look.MirrorSize, look.RippleSize, look.RippleSpeed, look.Gusts, look.GustSize, look.Bending, look.ShoreDepth));
    }

    [Theory]
    [InlineData("mirror", 0.3f)]
    [InlineData("mirrorSize", 0.7f)]
    [InlineData("rippleSize", 2.5f)]
    [InlineData("rippleSpeed", 1.5f)]
    [InlineData("gusts", 0.1f)]
    [InlineData("gustSize", 4f)]
    [InlineData("bending", 0.4f)]
    [InlineData("shoreDepth", 0.3f)]
    [InlineData("glitter", 2.5f)]
    [InlineData("ringSpeed", 3f)]
    [InlineData("ringHalfSeconds", 4f)]
    public void EveryOtherValueOfTheFileIsUsed(string name, float value)
    {
        string text = FormattableString.Invariant($"\"clearDistance\": 2, \"rippleStrength\": 0.3, \"{name}\": {value}");
        EffectWater water = Create(text);
        WaterRings rings = AddRings(water);
        water.Draw(new Frame(graphics), CreateArea());

        float used = name switch
        {
            "mirror" => water.Look.Mirror,
            "mirrorSize" => water.Look.MirrorSize,
            "rippleSize" => water.Look.RippleSize,
            "rippleSpeed" => water.Look.RippleSpeed,
            "gusts" => water.Look.Gusts,
            "gustSize" => water.Look.GustSize,
            "bending" => water.Look.Bending,
            "shoreDepth" => water.Look.ShoreDepth,
            "glitter" => water.Look.Glitter,
            "ringSpeed" => rings.Speed,
            _ => rings.HalfSeconds,
        };

        Assert.Equal(value, used, 4);
    }

    [Fact]
    public void SizeSpeedAndStrengthChangeTheRipples()
    {
        const string Values = "\"clearDistance\": 2, \"rippleStrength\": 0.2, \"rippleSize\": 1, \"rippleSpeed\": 1, \"gustSize\": 8, \"ringSpeed\": 1";
        EffectWater water = Create(Values, "\"size\": 2, \"speed\": 3, \"strength\": 1.5,");

        Assert.Equal((2f, 16f, 3f), (water.Look.RippleSize, water.Look.GustSize, water.Look.RippleSpeed));
        Assert.Equal(0.3f, water.Look.RippleStrength, 4);
        Assert.Equal(3f, AddRings(water).Speed);
        Assert.Equal(2f, water.Look.ClearDistance);
    }

    [Fact]
    public void ControlsAtTheirEndsStayPossible()
    {
        EffectWater strong = Create("\"clearDistance\": 2, \"rippleStrength\": 0.9, \"mirrorSize\": 0.1", "\"strength\": 20,");
        EffectWater nothing = Create("\"clearDistance\": 2, \"rippleStrength\": 0.9", "\"size\": 0.001, \"speed\": 0, \"strength\": 0,");

        Assert.Equal(1f, strong.Look.RippleStrength);
        Assert.Equal(0f, nothing.Look.RippleStrength);
        Assert.True(nothing.Look.RippleSize > 0f);
        Assert.True(AddRings(nothing).Speed > 0f);
    }

    [Fact]
    public void WhileItIsCalmTheGlitterIsSoft()
    {
        EffectWater water = Create("\"clearDistance\": 2, \"rippleStrength\": 0.3, \"glitter\": 2");
        Frame frame = new Frame(graphics);
        Mesh area = CreateArea();

        water.IsCalm = true;
        water.Draw(frame, area);
        Assert.Equal(2f * water.CalmShare, water.Look.Glitter, 4);

        water.IsCalm = false;
        water.Draw(frame, area);
        Assert.Equal(2f, water.Look.Glitter);
    }

    [Fact]
    public void ATouchMakesRingsThatComeToRest()
    {
        EffectWater water = EffectWater.Read(library, Lake);
        WaterRings rings = AddRings(water);
        Assert.True(rings.IsCalm);

        water.Touch(Vector2.Zero, radius: 0.4f, depth: 0.1f);
        water.Step(StepSeconds);
        Assert.False(rings.IsCalm);

        for (int step = 0; step < 60 * 60 && !rings.IsCalm; step++)
        {
            water.Step(StepSeconds);
        }

        Assert.True(rings.IsCalm);
    }

    [Fact]
    public void ATouchWithoutRingsSaysWhatIsMissing()
    {
        EffectWater water = EffectWater.Read(library, Lake);

        Assert.Contains("AddRings", Assert.Throws<InvalidOperationException>(() => water.Touch(Vector2.Zero, radius: 0.4f, depth: 0.1f)).Message);
    }

    [Fact]
    public void RingsOfAnotherWaterGetTheSpeedOfThisOne()
    {
        WaterRings rings = AddRings(Create("\"clearDistance\": 2, \"rippleStrength\": 0.3, \"ringSpeed\": 3"));

        _ = new EffectWater(Read("\"clearDistance\": 2, \"rippleStrength\": 0.3, \"ringSpeed\": 0.5, \"ringHalfSeconds\": 9", "")) { Rings = rings };

        Assert.Equal((0.5f, 9f), (rings.Speed, rings.HalfSeconds));
    }

    [Fact]
    public void AFileOfAnotherFamilySaysWhatItIs()
    {
        Assert.Contains("heavy-hit.json", Assert.Throws<ShvlchckException>(() => EffectWater.Read(library, Hit)).Message);
        Assert.Contains("This is water", Assert.Throws<ShvlchckException>(() => Effect.Read(library, Lake)).Message);
    }

    [Fact]
    public void AColorThatIsNotThereIsAMistake()
    {
        string json = Write("\"clearDistance\": 2, \"rippleStrength\": 0.3", "").Replace("{ \"deep\":", "{ \"night\":");

        Assert.Contains(EffectChecker.Check(Encoding.UTF8.GetBytes(json), "test.json", otherFiles: null), mistake => mistake.ToString().Contains("'water.deepColor' is \"deep\""));
    }

    [Fact]
    public void NoStepMakesGarbage()
    {
        EffectWater water = EffectWater.Read(library, Lake);
        AddRings(water);
        Run(water, steps: 20);
        long before = GC.GetAllocatedBytesForCurrentThread();

        Run(water, steps: 200);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static void Run(EffectWater water, int steps)
    {
        for (int step = 0; step < steps; step++)
        {
            water.Touch(new Vector2(step % 5 * 0.2f, 0f), radius: 0.3f, depth: 0.05f);
            water.Step(StepSeconds);
        }
    }

    private static WaterRings AddRings(EffectWater water)
    {
        return water.AddRings(new Vector2(-2f), new Vector2(4f), cellSize: 0.1f, _ => true);
    }

    private Mesh CreateArea()
    {
        Vector3[] places = [new(-2f, 0f, 2f), new(2f, 0f, 2f), new(2f, 0f, -2f), new(-2f, 0f, -2f)];
        return graphics.CreateMesh(new MeshData(
            [.. places.Select(place => new MeshVertex(place, Vector2.Zero, Color.White))], [0, 1, 2, 0, 2, 3]));
    }

    private static EffectWater Create(string values, string multipliers = "")
    {
        return new EffectWater(Read(values, multipliers));
    }

    private static EffectFile Read(string values, string multipliers)
    {
        return EffectText.Adjust(Encoding.UTF8.GetBytes(Write(values, multipliers)), ArtStyleName.Realistic);
    }

    private static string Write(string values, string multipliers)
    {
        return $$"""
            {
              "formatVersion": 1, "name": "Test", "about": "Test.", "theme": "water", "group": "Lake", "tags": ["test"],
              "views": ["3d"], "style": "realistic", "colors": { "deep": "#103040" }, {{multipliers}}
              "water": { "deepColor": "deep", {{values}} }
            }
            """;
    }
}
