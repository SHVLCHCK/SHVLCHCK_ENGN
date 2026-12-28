// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Effects.Tests;

/// <summary>Switches parts off, which hides them and moves nothing else.</summary>
public sealed class PartsThatAreOffTests
{
    private const float StepSeconds = 1f / 60f;

    private readonly EffectPlayer player = new(GraphicsDevice.CreateWithoutCard(), ParticleView.Flat);

    [Fact]
    public void NothingOfItIsSeenHeardOrFelt()
    {
        string parts = string.Join(", ", new[]
        {
            """{ "id": "lamp", "kind": "lamp", "color": "hot", "strength": 1, "reach": 3, "seconds": 1 }""",
            """{ "id": "ring", "kind": "shape", "form": "ring", "color": "hot", "size": 5, "seconds": 1 }""",
            """{ "id": "air", "kind": "bend", "form": "heat", "strength": 0.2, "size": 3 }""",
            """{ "id": "jolt", "kind": "feel", "shake": 1, "flash": 1, "seconds": 1 }""",
            """{ "id": "boom", "kind": "sound", "file": "boom.wav" }""",
            EffectSamples.Smoke,
            """{ "id": "tail", "kind": "ribbon", "color": "hot", "width": 1, "life": 1 }""",
        }.Select(SwitchOff));
        Effect effect = EffectSamples.Read($"{parts}, {EffectSamples.Sparks}");
        PlayingEffect playing = player.Start(effect, Vector3.Zero, chance: 1);

        for (int step = 0; step < 30; step++)
        {
            playing.MoveTo(new Vector3(step, 0f, 0f));
            player.Step(StepSeconds);
            Assert.True(player.Wishes.IsEmpty);
            Assert.Equal(10, player.ThingCount);
        }

        // Only the sparks paint something, and the stream that is off does not keep the effect alive.
        Assert.Equal(1f, effect.Seconds);
        Assert.InRange(player.MeasurePaintedArea(), 0.01f, 0.5f);
        Step(1f);
        Assert.False(playing.IsPlaying);
    }

    [Fact]
    public void WhatWaitsForItBeginsAtTheSameMoment()
    {
        string waiting = EffectSamples.Smoke.Replace("\"perSecond\": 20", "\"count\": 5, \"startAfter\": \"sparks\"");
        player.Start(EffectSamples.Read($"{SwitchOff(EffectSamples.Sparks)}, {waiting}"), Vector3.Zero);

        Step(0.95f);
        Assert.Equal(0, player.ThingCount);
        Assert.Equal(1, player.EffectCount);
        Step(0.1f);
        Assert.Equal(5, player.ThingCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NothingBurstsOutOfItOrIntoIt(bool isSourceOff)
    {
        string source = EffectSamples.Sparks.Replace("\"life\"", "\"burstInto\": [\"smoke\"], \"life\"");
        string target = EffectSamples.Smoke.Replace("\"perSecond\"", "\"count\"");
        player.Start(EffectSamples.Read(isSourceOff ? $"{SwitchOff(source)}, {target}" : $"{source}, {SwitchOff(target)}"), Vector3.Zero);

        Step(0.5f);
        Assert.Equal(isSourceOff ? 0 : 10, player.ThingCount);
        Step(0.7f);
        Assert.Equal(0, player.ThingCount);
        Assert.Equal(0, player.EffectCount);
    }

    [Fact]
    public void TheOthersLookAsBefore()
    {
        Effect alone = EffectSamples.Read($"{EffectSamples.Sparks}, {EffectSamples.Smoke}");
        Effect beside = EffectSamples.Read($"{EffectSamples.Sparks}, {EffectSamples.Smoke}, {SwitchOff(EffectSamples.Smoke.Replace("smoke", "more"))}");

        Assert.Equal(MeasureAfter(alone), MeasureAfter(beside));
    }

    [Fact]
    public void FlashesThatAreOffDoNotCount()
    {
        string[] flashes = [.. Enumerable.Range(0, 5).Select(index =>
            $$"""{ "id": "flash{{index}}", "kind": "feel", "flash": 1, "seconds": 0.1, "start": {{index * 2}}e-1 }""")];
        Assert.Contains("flashes 5 times", EffectSamples.FindMistake(EffectSamples.Write(string.Join(", ", flashes))));

        EffectSamples.Read(string.Join(", ", flashes.Select((flash, index) => index < 2 ? SwitchOff(flash) : flash)));
    }

    [Fact]
    public void AnEffectWithoutAnythingIsAMistake()
    {
        Assert.Contains("All parts are switched off", EffectSamples.FindMistake(EffectSamples.Write(SwitchOff(EffectSamples.Sparks))));
    }

    private static string SwitchOff(string part)
    {
        return part.Replace(" }", ", \"isOff\": true }");
    }

    private float MeasureAfter(Effect effect)
    {
        player.Clear();
        player.Start(effect, Vector3.Zero, chance: 5);
        Step(0.4f);
        return player.MeasurePaintedArea();
    }

    private void Step(float seconds)
    {
        for (float passed = 0f; passed < seconds; passed += StepSeconds)
        {
            player.Step(StepSeconds);
        }
    }
}
