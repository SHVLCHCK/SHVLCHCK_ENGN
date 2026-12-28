// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Effects.Tests;

/// <summary>Effects that bend the picture behind them. The tests of the graphics library say what that looks like.</summary>
public sealed class BendTests
{
    private const float StepSeconds = 1f / 60f;

    private const string Heat = """{ "id": "air", "kind": "bend", "form": "heat", "strength": 0.2, "size": 3, "heightForWidth": 2 }""";

    private const string Ring =
        """{ "id": "ring", "kind": "bend", "form": "ring", "strength": ["pulse", 0.4], "size": ["swell", 8], "seconds": 1, "ringWidth": 0.3 }""";

    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();
    private readonly Frame frame;

    public BendTests()
    {
        frame = new Frame(graphics);
    }

    [Fact]
    public void ARingGrowsAndIsStrongestInTheMiddleOfItsTime()
    {
        EffectPlayer player = Start(Ring);

        Bend early = DrawAfter(player, 0.1f)!.Value;
        Bend middle = DrawAfter(player, 0.4f)!.Value;
        Bend late = DrawAfter(player, 0.4f)!.Value;

        Assert.Equal(BendShape.Ring, middle.Shape);
        Assert.Equal(0.3f, middle.RingWidth, 4);
        Assert.True(early.Size.X < middle.Size.X && middle.Size.X < late.Size.X);
        Assert.Equal(0.4f, middle.Strength, 0.02f);
        Assert.True(early.Strength < 0.2f && late.Strength < 0.2f);
        Assert.Null(DrawAfter(player, 0.2f));
        Assert.Equal(0, player.EffectCount);
    }

    [Fact]
    public void HotAirGoesOnUntilTheGameEndsItAndThenGoesOutSoftly()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        PlayingEffect playing = player.Start(EffectSamples.Read(Heat), new Vector3(2f, 1f, 0f));

        Bend bend = DrawAfter(player, 5f)!.Value;
        Assert.Equal(new Vector2(3f, 6f), bend.Size);
        Assert.Equal(new Vector3(2f, 1f, 0f), bend.Position);
        Assert.Equal(0.2f, bend.Strength, 4);
        Assert.Equal(5f, bend.Seconds, 0.03f);

        playing.End();
        Bend goingOut = DrawAfter(player, 0.1f)!.Value;
        Assert.InRange(goingOut.Strength, 0.01f, 0.19f);
        Assert.Null(DrawAfter(player, 2f));
        Assert.False(playing.IsPlaying);
    }

    [Fact]
    public void PixelArtBendsByWholePixelsAndSelfDrawnPicturesStandStillForAWhile()
    {
        ArtStyle style = ArtStyle.PixelArt with { PicturesPerSecond = 10f };
        EffectPlayer player = Start(Heat, style);

        Bend first = DrawAfter(player, 1.02f)!.Value;
        Bend soon = DrawAfter(player, 0.03f)!.Value;
        Bend later = DrawAfter(player, 0.1f)!.Value;

        Assert.Equal(1f / style.PixelsPerUnit!.Value, first.PixelSize, 0.0001f);
        Assert.Equal(first.Seconds, soon.Seconds);
        Assert.Equal(0.1f, later.Seconds - first.Seconds, 0.001f);
    }

    [Fact]
    public void AStyleWithoutANumberOfPicturesMovesInEveryStep()
    {
        EffectPlayer player = Start(Heat, ArtStyle.PixelArt with { PicturesPerSecond = null });

        float first = DrawAfter(player, 1f)!.Value.Seconds;
        float next = DrawAfter(player, StepSeconds)!.Value.Seconds;

        Assert.Equal(StepSeconds, next - first, 0.001f);
    }

    [Fact]
    public void ALargerEffectBendsMoreOfThePicture()
    {
        Bend usual = DrawAfter(Start(Heat), 0.5f)!.Value;
        Bend large = DrawAfter(Start(Heat, more: "\"size\": 2,"), 0.5f)!.Value;

        Assert.Equal(usual.Size * 2f, large.Size);
        Assert.Equal(usual.Strength * 2f, large.Strength, 4);
        Assert.Equal(usual.WaveLength * 2f, large.WaveLength, 4);
    }

    [Fact]
    public void ABendCountsAsPainted()
    {
        EffectPlayer player = Start(Heat);
        DrawAfter(player, 0.5f);

        Assert.Equal(18f, player.MeasurePaintedArea(), 0.01f);
    }

    [Theory]
    [InlineData("heat", "ringWidth", "0.3")]
    [InlineData("ring", "waveLength", "2")]
    public void AValueOfTheOtherFormIsFound(string form, string name, string value)
    {
        string part = $$"""{ "id": "a", "kind": "bend", "form": "{{form}}", "strength": 0.2, "size": 3, "seconds": 1, "{{name}}": {{value}} }""";

        Assert.Contains(name, EffectSamples.FindMistake(EffectSamples.Write(part)));
    }

    [Theory]
    [InlineData(false, 1f)]
    [InlineData(true, 3f)]
    public void OnlyBrightLightLetsParticlesShineBrighterThanWhite(bool hasBrightLight, float brightness)
    {
        EffectPlayer player = Start(EffectSamples.Sparks.Replace("\"count\"", "\"shine\": 3, \"count\""));
        player.Step(StepSeconds);
        frame.Begin(blend: 1f, new ScreenSize(200, 100));

        if (hasBrightLight)
        {
            frame.UseBrightLight(new BrightLight());
        }

        player.Draw(frame, frame.Blend);

        Assert.Equal(brightness, frame.DrawList.Glows[0].Brightness, 4);
    }

    private EffectPlayer Start(string parts, ArtStyle? style = null, string more = "")
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        player.Start(EffectSamples.Read(parts, more, style), Vector3.Zero);
        return player;
    }

    /// <summary>Lets some time pass, and gives the only bend of the picture then.</summary>
    private Bend? DrawAfter(EffectPlayer player, float seconds)
    {
        int steps = (int)MathF.Round(seconds / StepSeconds);

        for (int step = 0; step < steps; step++)
        {
            player.Step(StepSeconds);
        }

        frame.Begin(blend: 1f, new ScreenSize(200, 100));
        player.Draw(frame, frame.Blend);
        return frame.DrawList.Bends.Length == 0 ? null : Assert.Single(frame.DrawList.Bends.ToArray());
    }
}
