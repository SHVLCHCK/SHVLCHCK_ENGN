// 261230_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Effects.Tests;

public sealed class EffectPlayerTests
{
    private const float StepSeconds = 1f / 60f;

    private const string Lamp = """{ "id": "lamp", "kind": "lamp", "color": "hot", "strength": 1, "reach": 3, "flicker": 0.5 }""";

    private const string Bend = """{ "id": "air", "kind": "bend", "form": "heat", "strength": 0.2, "size": 3 }""";

    private readonly GraphicsDevice graphics = GraphicsDevice.CreateWithoutCard();

    [Fact]
    public void ABurstComesAtOnceAndIsOverByItself()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        PlayingEffect playing = player.Start(EffectSamples.Read(EffectSamples.Sparks), Vector3.Zero);

        player.Step(StepSeconds);

        Assert.Equal(10, player.ThingCount);
        Step(player, 1.1f);
        Assert.Equal(0, player.ThingCount);
        Assert.Equal(0, player.EffectCount);
        Assert.False(playing.IsPlaying);
    }

    [Fact]
    public void AStreamGoesOnUntilTheGameEndsIt()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        PlayingEffect playing = player.Start(EffectSamples.Read(EffectSamples.Smoke), Vector3.Zero);
        Step(player, 5f);
        Assert.InRange(player.ThingCount, 9, 11);

        playing.End();
        player.Step(StepSeconds);

        Assert.InRange(player.ThingCount, 8, 11);
        Assert.True(playing.IsPlaying);
        Step(player, 0.6f);
        Assert.False(playing.IsPlaying);
    }

    [Fact]
    public void TheLastOneOfAnEffectIsTheOneThatBeganLast()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        Effect effect = EffectSamples.Read(EffectSamples.Sparks);

        // Its place was used before, which says nothing about when an effect began.
        player.Start(effect, Vector3.Zero).Stop();
        player.Start(effect, Vector3.Zero);
        Step(player, 0.5f);
        player.Start(effect, Vector3.One);
        player.Step(StepSeconds);

        Assert.Equal(StepSeconds, player.FindLast(effect)!.Seconds, 0.001f);
        Step(player, 1.5f);
        Assert.Null(player.FindLast(effect));
    }

    [Fact]
    public void StoppingLeavesNothingAndKeepsTheOthers()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat);
        Effect effect = EffectSamples.Read(EffectSamples.Sparks);
        PlayingEffect first = player.Start(effect, Vector3.Zero);
        PlayingEffect second = player.Start(effect, Vector3.One);
        player.Step(StepSeconds);

        first.Stop();

        Assert.False(first.IsPlaying);
        Assert.True(second.IsPlaying);
        Assert.Equal(10, player.ThingCount);
        Assert.Equal(1, player.EffectCount);
    }

    [Fact]
    public void StoppingRemovesItsWordsAndKeepsTheOthers()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat) { WordFont = EffectSamples.LoadFont(graphics) };
        Effect effect = EffectSamples.Read("""{ "id": "word", "kind": "word", "color": "hot", "size": 0.5, "seconds": 1 }""");
        PlayingEffect first = player.Start(effect, Vector3.Zero);
        first.Say("First");
        player.Start(effect, Vector3.One).Say("Second");
        player.Step(StepSeconds);
        Assert.Equal(2, player.WordCount);

        first.Stop();

        Assert.Equal(1, player.WordCount);
    }

    /// <summary>A word can fly on when its effect is over, and another one has its place by then.</summary>
    [Fact]
    public void OnlyTheWordsOfThatOneEffectAreRemovedFromItsPlace()
    {
        WordStore words = new();
        words.Add(new EffectWord { Text = "old", Slot = 1, EffectNumber = 1 });
        words.Add(new EffectWord { Text = "new", Slot = 1, EffectNumber = 2 });
        words.Add(new EffectWord { Text = "other", Slot = 2, EffectNumber = 2 });

        words.Remove(1, 2);

        Assert.Equal(["old", "other"], words.Words.ToArray().Select(word => word.Text));
    }

    [Fact]
    public void AnOldHandleDoesNotTouchTheNextEffect()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat, mostEffects: 1);
        Effect effect = EffectSamples.Read(EffectSamples.Sparks);
        PlayingEffect first = player.Start(effect, Vector3.Zero);
        Assert.False(player.Start(effect, Vector3.Zero).IsPlaying);
        first.Stop();
        PlayingEffect second = player.Start(effect, Vector3.Zero);

        first.Stop();

        Assert.True(second.IsPlaying);
    }

    [Theory]
    [InlineData("startWith", 0.5f)]
    [InlineData("startAfter", 1.5f)]
    public void APartWaitsForAnother(string way, float begin)
    {
        string knock = $$"""{ "id": "knock", "kind": "feel", "{{way}}": "sparks", "start": 0.5, "shake": 0.1, "seconds": 0.2 }""";
        EffectPlayer player = new(graphics, ParticleView.Flat);
        player.Start(EffectSamples.Read($"{knock}, {EffectSamples.Sparks}"), Vector3.Zero);
        float seconds = 0f;

        while (player.Wishes.IsEmpty)
        {
            Assert.True(seconds < 5f);
            player.Step(StepSeconds);
            seconds += StepSeconds;
        }

        Assert.Equal(begin, seconds, 0.03f);
    }

    [Fact]
    public void WhatWaitsForAnEndlessPartBeginsWhenTheGameEndsIt()
    {
        string last = EffectSamples.Sparks.Replace("\"count\"", "\"startAfter\": \"lamp\", \"count\"");
        EffectPlayer player = new(graphics, ParticleView.Flat);
        PlayingEffect playing = player.Start(EffectSamples.Read($"{Lamp}, {last}"), Vector3.Zero);
        Step(player, 3f);
        Assert.Equal(0, player.ThingCount);

        playing.End();
        Step(player, 0.5f);

        Assert.Equal(10, player.ThingCount);
        Step(player, 2f);
        Assert.False(playing.IsPlaying);
    }

    [Fact]
    public void TheSameChanceGivesTheSameEffect()
    {
        Assert.Equal(DrawAfterAWhile(chance: 4), DrawAfterAWhile(chance: 4));
        Assert.NotEqual(DrawAfterAWhile(chance: 4), DrawAfterAWhile(chance: 5));

        float[] DrawAfterAWhile(int chance)
        {
            string part = EffectSamples.Sparks.Replace("\"size\": 0.2", "\"size\": [0.1, 1], \"sidewaysSpeed\": [1, 5]");
            EffectPlayer player = new(graphics, ParticleView.Space);
            player.Start(EffectSamples.Read(part), Vector3.Zero, chance);
            Step(player, 0.4f);
            return [player.MeasurePaintedArea()];
        }
    }

    [Fact]
    public void WishesLastForOneStep()
    {
        string parts = """
            { "id": "knock", "kind": "feel", "shake": 0.2, "flash": 0.4, "color": "hot", "seconds": 0.5 },
            { "id": "bang", "kind": "sound", "file": "bang.wav", "volume": 0.5 }
            """;
        EffectPlayer player = new(graphics, ParticleView.Flat);
        player.Start(EffectSamples.Read(parts), new Vector3(1f, 2f, 0f));

        player.Step(StepSeconds);

        EffectWish[] wishes = player.Wishes.ToArray();
        Assert.Equal([EffectWishKind.Shake, EffectWishKind.Flash, EffectWishKind.Sound], wishes.Select(wish => wish.Kind));
        Assert.Equal(0.2f, wishes[0].Strength, 0.001f);
        Assert.Equal(0.4f, wishes[1].Strength, 0.001f);
        Assert.Equal("bang.wav", wishes[2].File);
        Assert.Equal(new Vector3(1f, 2f, 0f), wishes[2].Place);
        player.Step(StepSeconds);
        Assert.True(player.Wishes.IsEmpty);
    }

    [Fact]
    public void CalmEffectsShakeAndFlashLess()
    {
        string knock = """{ "id": "knock", "kind": "feel", "shake": 0.2, "flash": 0.4, "color": "hot", "seconds": 0.5 }""";
        EffectPlayer player = new(graphics, ParticleView.Flat) { IsCalm = true, CalmShare = 0.5f };
        player.Start(EffectSamples.Read(knock), Vector3.Zero);

        player.Step(StepSeconds);

        Assert.Equal(0.1f, player.Wishes[0].Strength, 0.001f);
        Assert.Equal(0.2f, player.Wishes[1].Strength, 0.001f);
    }

    [Fact]
    public void ManyEffectsAtOnceFlashThreeTimesInOneSecond()
    {
        Effect effect = EffectSamples.Read("""{ "id": "f", "kind": "feel", "flash": 0.4, "color": "hot", "seconds": 0.1 }""");
        EffectPlayer player = new(graphics, ParticleView.Flat);
        int flashes = 0;
        float lastFlash = float.NegativeInfinity;

        for (int step = 0; step < 58; step++)
        {
            player.Start(effect, Vector3.Zero);
            player.Step(StepSeconds);

            // Flashes that are so close together look like one.
            if (player.Wishes.Length > 0 && (step * StepSeconds) - lastFlash > EffectTimes.SameMoment)
            {
                flashes++;
                lastFlash = step * StepSeconds;
            }
        }

        Assert.Equal(3, flashes);
    }

    [Fact]
    public void ThereAreNeverTooManyThings()
    {
        EffectPlayer player = new(graphics, ParticleView.Flat, mostThings: 15);
        Effect effect = EffectSamples.Read(EffectSamples.Sparks);
        player.Start(effect, Vector3.Zero);
        player.Start(effect, Vector3.Zero);

        player.Step(StepSeconds);

        Assert.Equal(15, player.ThingCount);
    }

    [Fact]
    public void AControlMultipliesWhatItNames()
    {
        const string Control = """ "controls": [{ "name": "A", "about": "B.", "value": 1.5, "changes": ["sparks.count"] }],""";
        EffectPlayer player = new(graphics, ParticleView.Flat);
        player.Start(EffectSamples.Read(EffectSamples.Sparks, Control), Vector3.Zero);

        player.Step(StepSeconds);

        Assert.Equal(15, player.ThingCount);
    }

    [Theory]
    [InlineData(ArtStyleName.Realistic)]
    [InlineData(ArtStyleName.Cartoon)]
    [InlineData(ArtStyleName.PixelArt)]
    public void PlayingMakesNoGarbage(ArtStyleName style)
    {
        Effect effect = EffectSamples.Read($"{EffectSamples.Sparks}, {EffectSamples.Smoke}, {Lamp}, {Bend}", style: ArtStyle.Get(style));
        EffectPlayer player = new(graphics, ParticleView.Flat);
        Frame frame = new(graphics);
        WorldEffects world = new();
        PlayRound();
        long least = long.MaxValue;

        // The runtime sometimes counts something that nobody here made, so one round without garbage is enough.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            PlayRound();
            least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        Assert.Equal(0, least);

        void PlayRound()
        {
            PlayingEffect playing = player.Start(effect, Vector3.Zero, chance: 1);

            for (int step = 0; step < 90; step++)
            {
                playing.MoveTo(new Vector3(step, 0f, 0f));
                player.Step(StepSeconds);
                frame.Begin(blend: 0.5f, new ScreenSize(200, 100));
                frame.UseEffects(world);
                player.Draw(frame, frame.Blend);
            }

            playing.Stop();
        }
    }

    private static void Step(EffectPlayer player, float seconds)
    {
        for (float done = 0f; done < seconds; done += StepSeconds)
        {
            player.Step(StepSeconds);
        }
    }
}
