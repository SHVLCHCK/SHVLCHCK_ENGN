// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Effects.Tests;

/// <summary>The lamps of effects in a world with depth. The tests of the graphics library say what their light looks like.</summary>
public sealed class LampsInSpaceTests
{
    private const float StepSeconds = 1f / 60f;

    private const string Blast =
        """{ "id": "light", "kind": "lamp", "color": "hot", "strength": ["quickFade", 6], "reach": 9, "seconds": 0.4, "up": 0.5 }""";

    private const string Bulb = """{ "id": "light", "kind": "lamp", "color": "hot", "strength": 2, "reach": 5, "heightForWidth": 0.5 }""";

    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
    private readonly Frame frame;

    public LampsInSpaceTests()
    {
        frame = new Frame(graphics);
    }

    [Fact]
    public void AShortStrongLampShinesAndGoesOut()
    {
        EffectPlayer player = Start(Blast, out _);

        Lamp early = Assert.Single(DrawAfter(player, 0.02f));
        Lamp late = Assert.Single(DrawAfter(player, 0.25f));

        Assert.InRange(early.Strength, 4f, 6f);
        Assert.InRange(late.Strength, 0.001f, 2f);
        Assert.Equal(new Vector3(0f, 0.5f, 0f), early.Position);
        Assert.Equal(Vector3.Zero, early.Direction);
        Assert.Empty(DrawAfter(player, 0.2f));
    }

    [Fact]
    public void ALampFollowsWhatItHangsOn()
    {
        EffectPlayer player = Start(Bulb, out PlayingEffect playing);
        DrawAfter(player, 0.1f);

        playing.MoveTo(new Vector3(3f, 2f, -7f));

        Assert.Equal(new Vector3(3f, 2f, -7f), Assert.Single(DrawAfter(player, StepSeconds)).Position);
    }

    /// <summary>The directions were worked out by hand.</summary>
    [Theory]
    [InlineData("", 0f, -1f, 0f)]
    [InlineData(""", "raisedDegrees": 90 """, 1f, 0f, 0f)]
    [InlineData(""", "raisedDegrees": 180 """, 0f, 1f, 0f)]
    [InlineData(""", "raisedDegrees": 90, "aimDegrees": 90 """, 0f, 0f, -1f)]
    [InlineData(""", "raisedDegrees": 90, "aimDegrees": 180 """, -1f, 0f, 0f)]
    [InlineData(""", "raisedDegrees": 45, "aimDegrees": 270 """, 0f, -0.7071f, 0.7071f)]
    public void AConePointsWhereItsFileSays(string values, float x, float y, float z)
    {
        Lamp lamp = Assert.Single(DrawAfter(Start(WriteCone(values), out _), 0.1f));

        Assert.InRange(Vector3.Distance(new Vector3(x, y, z), lamp.Direction), 0f, 0.001f);
        Assert.Equal(40f, lamp.ConeDegrees);
        Assert.Equal(new Lamp(1f).ConeSoftness, lamp.ConeSoftness);
    }

    [Fact]
    public void AConeWithoutAnAimTurnsWithTheEffect()
    {
        EffectPlayer player = Start(WriteCone(""", "raisedDegrees": 90, "coneSoftness": 0.2 """), out PlayingEffect playing);
        playing.PointAlong(new Vector3(0f, 0f, 5f));

        Lamp lamp = Assert.Single(DrawAfter(player, 0.1f));

        Assert.InRange(Vector3.Distance(Vector3.UnitZ, lamp.Direction), 0f, 0.001f);
        Assert.Equal(0.2f, lamp.ConeSoftness);
    }

    [Fact]
    public void InAFlatWorldAConeIsALampAsBefore()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        player.Start(EffectSamples.Read(WriteCone(""", "raisedDegrees": 90, "heightForWidth": 0.7 """)), Vector3.Zero);
        player.Step(StepSeconds);
        frame.Begin(blend: 1f, new ScreenSize(200, 100));
        frame.UseCamera(new Camera { View = CameraView.Flat });
        frame.UseEffects(new WorldEffects());

        player.Draw(frame, frame.Blend);

        frame.ThrowIfWrong();
        Lamp lamp = Assert.Single(frame.DrawList.Lamps.ToArray());
        Assert.Equal(Vector3.Zero, lamp.Direction);
        Assert.Equal(0.7f, lamp.HeightForWidth);
    }

    [Fact]
    public void WithoutALightNoLampShinesAndNothingFails()
    {
        EffectPlayer player = Start(Bulb, out _);
        player.Step(StepSeconds);
        frame.Begin(blend: 1f, new ScreenSize(200, 100));
        frame.UseCamera(new Camera { View = CameraView.Perspective });

        player.Draw(frame, frame.Blend);

        Assert.Empty(frame.DrawList.Lamps.ToArray());
        frame.ThrowIfWrong();
    }

    [Theory]
    [InlineData(ParticleView.Space, true, true)]
    [InlineData(ParticleView.Space, false, false)]
    [InlineData(ParticleView.Flat, true, false)]
    public void OnlyParticlesThatAskForItTakeTheLightOfA3DWorld(ParticleView view, bool asks, bool isLit)
    {
        EffectPlayer player = new(graphics, view);
        player.Start(EffectSamples.Read(EffectSamples.Smoke.Replace("\"life\"", $"\"isLit\": {(asks ? "true" : "false")}, \"life\"")), Vector3.Zero);
        player.Step(StepSeconds);
        frame.Begin(blend: 1f, new ScreenSize(200, 100));

        player.Draw(frame, frame.Blend);

        Assert.Equal(isLit, frame.DrawList.HasLitSprites);
    }

    [Theory]
    [InlineData("coneSoftness", "0.5")]
    [InlineData("raisedDegrees", "20")]
    [InlineData("aimDegrees", "20")]
    public void AValueOfAConeNeedsACone(string name, string value)
    {
        string part = $$"""{ "id": "a", "kind": "lamp", "color": "hot", "strength": 1, "reach": 3, "{{name}}": {{value}} }""";

        string mistake = EffectSamples.FindMistake(EffectSamples.Write(part));

        Assert.Contains(name, mistake);
        Assert.Contains("coneDegrees", mistake);
    }

    private static string WriteCone(string values)
    {
        return $$"""{ "id": "light", "kind": "lamp", "color": "hot", "strength": 2, "reach": 5, "coneDegrees": 40 {{values}} }""";
    }

    private EffectPlayer Start(string parts, out PlayingEffect playing)
    {
        EffectPlayer player = new(graphics, ParticleView.Space);
        playing = player.Start(EffectSamples.Read(parts), Vector3.Zero);
        return player;
    }

    /// <summary>Lets some time pass, and gives the lamps of the picture then.</summary>
    private Lamp[] DrawAfter(EffectPlayer player, float seconds)
    {
        int steps = (int)MathF.Round(seconds / StepSeconds);

        for (int step = 0; step < steps; step++)
        {
            player.Step(StepSeconds);
        }

        frame.Begin(blend: 1f, new ScreenSize(200, 100));
        frame.UseCamera(new Camera { View = CameraView.Perspective });
        frame.UseLight(new Light());
        player.Draw(frame, frame.Blend);
        frame.ThrowIfWrong();
        return frame.DrawList.Lamps.ToArray();
    }
}
