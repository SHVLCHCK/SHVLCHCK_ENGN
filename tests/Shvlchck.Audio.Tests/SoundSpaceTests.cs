// 270101_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Audio.Tests;

/// <summary>Plays sounds that come from a place, and compares what is heard with numbers that were worked out.</summary>
public sealed class SoundSpaceTests
{
    private const float Reach = 20f;

    private readonly SoundMixer mixer = new();
    private readonly SoundSpace space;
    private readonly Ear ear;

    public SoundSpaceTests()
    {
        space = mixer.Space;
        ear = new Ear(mixer);
    }

    [Theory]
    [InlineData(0f, 1f)]
    [InlineData(2f, 0.642857f)]
    [InlineData(5f, 0.375f)]
    [InlineData(10f, 0.166667f)]
    [InlineData(19f, 0.0104167f)]
    [InlineData(20f, 0f)]
    [InlineData(500f, 0f)]
    public void DistanceMakesASoundQuieter(float distance, float share)
    {
        space.PlayLoop(Ear.CreateSteady(), new SoundPlace(new Vector2(0f, distance), Reach));

        (float left, float right) = ear.FindLoudness();

        Assert.Equal(0.5f * share, left, tolerance: 0.0005f);
        Assert.Equal(left, right, tolerance: 0.0001f);
    }

    [Fact]
    public void ASoundRightHereIsAsLoudAsWithoutAPlace()
    {
        SoundMixer other = new();
        other.PlayLoop(Ear.CreateTone(500));
        space.PlayLoop(Ear.CreateTone(500), new SoundPlace(Vector2.Zero, Reach));

        Assert.Equal(Ear.FindDecibels(new Ear(other).Listen()), Ear.FindDecibels(ear.Listen()), tolerance: 0.05f);
    }

    [Theory]
    [InlineData(10f, 0f)]
    [InlineData(-10f, 0f)]
    [InlineData(3f, 4f)]
    [InlineData(-0.2f, 0f)]
    public void TheSideMakesASoundLouderOnOneEar(float x, float y)
    {
        Vector2 position = new(x, y);
        space.PlayLoop(Ear.CreateSteady(), new SoundPlace(position, Reach));

        float farness = position.Length() / Reach;
        float near = 0.5f * (1f - farness) / (1f + (4f * farness));
        float side = 0.9f * x / (position.Length() + 0.5f);
        (float left, float right) = ear.FindLoudness();

        Assert.Equal(near * MathF.Min(1f, 1f - side), left, tolerance: 0.0005f);
        Assert.Equal(near * MathF.Min(1f, 1f + side), right, tolerance: 0.0005f);
    }

    [Fact]
    public void InAWorldWithDepthTheSideDependsOnWhereOneLooks()
    {
        space.PlayLoop(Ear.CreateSteady(), new SoundPlace(new Vector3(5f, 0f, 0f), Reach));

        space.MoveListener(Vector3.Zero, forward: -Vector3.UnitZ, Vector3.UnitY);
        (float left, float right) = ear.FindLoudness();
        Assert.True(right > 3f * left);

        space.MoveListener(Vector3.Zero, forward: Vector3.UnitZ, Vector3.UnitY);
        (left, right) = ear.FindLoudness();
        Assert.True(left > 3f * right);

        space.MoveListener(Vector3.Zero, forward: Vector3.UnitX, Vector3.UnitY);
        (left, right) = ear.FindLoudness();
        Assert.Equal(left, right, tolerance: 0.0005f);
    }

    [Fact]
    public void DistanceTakesTheHighTonesFirst()
    {
        Assert.True(FindShareAt(distance: 15f, hertz: 6000) < FindShareAt(distance: 15f, hertz: 300) / 3f);
        Assert.Equal(FindShareAt(distance: 0f, hertz: 300), FindShareAt(distance: 0f, hertz: 6000), tolerance: 0.02f);

        static float FindShareAt(float distance, int hertz)
        {
            SoundMixer own = new();
            own.Space.PlayLoop(Ear.CreateTone(hertz), new SoundPlace(new Vector2(0f, distance), Reach));
            Ear ownEar = new(own);
            ownEar.Listen();
            return MathF.Sqrt(Ear.FindPower(ownEar.Listen()) * 2f) / 0.5f;
        }
    }

    [Theory]
    [InlineData(34.3f, 1.1f)]
    [InlineData(-34.3f, 0.9f)]
    [InlineData(17.15f, 1.05f)]
    public void MovementChangesThePitch(float metersPerSecond, float expected)
    {
        const int Hertz = 400;
        const float Begin = 200f;
        PlayingSound siren = space.PlayLoop(Ear.CreateTone(Hertz), new SoundPlace(new Vector2(0f, Begin), reach: 1000f));
        float[] heard = ear.ListenWhile(seconds: 2f, time => siren.MoveTo(new Vector2(0f, Begin - (metersPerSecond * time))));

        Assert.Equal(Hertz * expected, Ear.FindHertz(heard[(heard.Length / 2)..]), tolerance: 0.5f);
    }

    [Fact]
    public void AListenerWhoMovesChangesThePitchToo()
    {
        space.PlayLoop(Ear.CreateTone(400), new SoundPlace(new Vector2(0f, 200f), reach: 1000f));
        float[] heard = ear.ListenWhile(seconds: 2f, time => space.MoveListener(new Vector2(0f, 34.3f * time)));

        Assert.Equal(440f, Ear.FindHertz(heard[(heard.Length / 2)..]), tolerance: 0.5f);
    }

    [Fact]
    public void WithoutPitchOfMovementItStays()
    {
        space.PitchOfMovement = 0f;
        PlayingSound siren = space.PlayLoop(Ear.CreateTone(400), new SoundPlace(new Vector2(0f, 200f), reach: 1000f));
        float[] heard = ear.ListenWhile(seconds: 1f, time => siren.MoveTo(new Vector2(0f, 200f - (50f * time))));

        Assert.Equal(400f, Ear.FindHertz(heard), tolerance: 0.1f);
    }

    [Fact]
    public void AFarSoundCanComeLater()
    {
        space.ArrivesLate = true;
        space.Play(Ear.CreateSteady(), new SoundPlace(new Vector2(0f, 171.5f), reach: 1000f));
        float[] heard = Ear.TakeSide(ear.Listen(seconds: 1f), side: 0);

        Assert.Equal(0.5f, (float)Array.FindIndex(heard, sample => sample > 0f) / Ear.Rate, tolerance: 0.0005f);
        Assert.True(heard[^1] > 0.05f);
    }

    [Fact]
    public void UsuallyAFarSoundIsHeardAtOnce()
    {
        space.Play(Ear.CreateSteady(), new SoundPlace(new Vector2(0f, 171.5f), reach: 1000f));

        Assert.True(ear.Listen(seconds: 0.002f)[^1] > 0f);
    }

    [Fact]
    public void OneThatIsStoppedBeforeItIsHereEnds()
    {
        space.ArrivesLate = true;
        PlayingSound thunder = space.PlayLoop(Ear.CreateSteady(), new SoundPlace(new Vector2(0f, 3000f), reach: 9000f));
        ear.Listen(seconds: 0.1f);
        thunder.Stop();
        ear.Listen(seconds: 0.1f);

        Assert.False(thunder.IsPlaying);
    }

    [Fact]
    public void OneThatIsStoppedBeforeItIsHereIsNeverHeard()
    {
        space.ArrivesLate = true;
        PlayingSound shot = space.Play(Ear.CreateSteady(), new SoundPlace(new Vector2(0f, 171.5f), reach: 1000f));
        Assert.All(ear.Listen(seconds: 0.1f), sample => Assert.Equal(0f, sample));

        shot.Stop(fadeSeconds: 0.2f);

        Assert.All(ear.Listen(seconds: 1f), sample => Assert.Equal(0f, sample));
        Assert.False(shot.IsPlaying);
    }

    [Fact]
    public void ASlowWorldSoundsLower()
    {
        space.PlayLoop(Ear.CreateTone(400), new SoundPlace(Vector2.Zero, Reach));
        space.Speed = 0.5f;
        ear.Listen(seconds: 1f);
        Assert.Equal(200f, Ear.FindHertz(ear.Listen()), tolerance: 0.2f);

        space.Speed = 1f;
        ear.Listen(seconds: 1.5f);
        Assert.Equal(400f, Ear.FindHertz(ear.Listen()), tolerance: 0.2f);
    }

    [Fact]
    public void PitchAndVolumeCanChange()
    {
        PlayingSound motor = space.PlayLoop(Ear.CreateTone(400), new SoundPlace(Vector2.Zero, Reach));
        PlayingSound hum = space.Play(new CountingEffect(0f, 0f), new SoundPlace(Vector2.Zero, Reach));
        motor.ChangePitch(1.5f);
        motor.ChangeVolume(0.5f);
        hum.ChangePitch(1.5f);
        ear.Listen();
        float[] heard = ear.Listen();

        Assert.Equal(600f, Ear.FindHertz(heard), tolerance: 0.2f);
        Assert.Equal(0.25f, heard.Max(), tolerance: 0.001f);
    }

    [Fact]
    public void ASoundAllAroundKeepsItsSides()
    {
        space.ListenerRoom = new SoundRoom(new SoundRoomSettings { Size = 10f, Hardness = 0.8f, Strength = 1f });
        space.MoveListener(new Vector2(900f, 0f));
        space.Play(new CountingEffect(0.5f, -0.25f), SoundPlace.Everywhere);

        (float left, float right) = ear.FindLoudness();
        Assert.Equal((0.5f, -0.25f), (MathF.Round(left, 4), MathF.Round(right, 4)));
    }

    [Fact]
    public void NothingClicksWhenASoundOrTheListenerJumps()
    {
        PlayingSound tone = space.PlayLoop(Ear.CreateTone(200), new SoundPlace(Vector2.Zero, Reach));
        ear.Listen();
        float steady = Ear.FindLargestJump(ear.Listen());
        float[] heard = ear.ListenWhile(seconds: 2f, time =>
        {
            tone.MoveTo(new Vector2((int)(time * 7f) % 2 == 0 ? 0f : 18f, 0f));
            space.MoveListener(new Vector2(0f, (int)(time * 5f) % 2 == 0 ? 0f : 12f));
        });

        Assert.InRange(Ear.FindLargestJump(heard), 0f, steady * 1.1f);
    }

    [Fact]
    public void ManyStepsAreAsSmoothAsOneMovement()
    {
        PlayingSound tone = space.PlayLoop(Ear.CreateTone(1000), new SoundPlace(new Vector2(-30f, 5f), reach: 60f));
        float[] heard = ear.ListenWhile(seconds: 2f, time => tone.MoveTo(new Vector2(-30f + (30f * time), 5f)));
        float steady = 0.5f * MathF.Tau * 1000f * 1.1f / Ear.Rate;

        Assert.InRange(Ear.FindLargestJump(heard), 0f, steady);
    }

    [Fact]
    public void ABangLetsMusicAndChosenSoundsStepBack()
    {
        MusicDip dip = new() { Volume = 0.2f, SecondsDown = 0.05f, SecondsHeld = 0.1f, SecondsUp = 0.2f };
        mixer.PlayMusic(Ear.CreateSteady(0.4f));
        space.Play(new CountingEffect(0.2f, 0.2f), new SoundPlace(Vector2.Zero, Reach) { StepsBack = true });
        space.Play(new CountingEffect(0.1f, 0.1f), new SoundPlace(Vector2.Zero, Reach));
        Assert.Equal(0.7f, ear.FindLoudness().Left, tolerance: 0.001f);

        space.StepBack(dip, seconds: 0.3f);
        Assert.Equal(0.08f + 0.04f + 0.1f, ear.Listen(seconds: 0.25f)[^1], tolerance: 0.001f);
        ear.Listen(seconds: 1f);
        Assert.Equal(0.7f, ear.FindLoudness().Left, tolerance: 0.001f);
    }

    [Fact]
    public void OtherSoundsStayExactlyTheSame()
    {
        SoundMixer without = new();
        SoundEcho[] echoes = [CreateEcho(), CreateEcho()];
        SoundRoom room = new(new SoundRoomSettings { Size = 20f, Hardness = 0.9f, Strength = 1f });
        space.ListenerRoom = room;
        space.PlayLoop(Ear.CreateTone(100), new SoundPlace(Vector2.Zero, Reach), volume: 0f);

        foreach ((SoundMixer player, SoundEcho echo) in new[] { (without, echoes[0]), (mixer, echoes[1]) })
        {
            player.PlayEffect(Ear.CreateTone(700, loudness: 0.3f), volume: 0.7f, pan: 0.3f, pitch: 1.3f, echo);
            player.PlayLoop(Ear.CreateTone(300, loudness: 0.3f), volume: 0.5f, pan: -0.6f);
            player.PlayEffect(new CountingEffect(0.1f, -0.1f), volume: 0.5f);
            player.PlayMusic(Ear.CreateTone(150, loudness: 0.3f), volume: 0.8f);
        }

        Assert.True(new Ear(without).Listen(seconds: 2f).AsSpan().SequenceEqual(ear.Listen(seconds: 2f)));

        static SoundEcho CreateEcho()
        {
            return new SoundEcho(new EchoSettings { Size = 12f, Strength = 0.5f, Seconds = 1f });
        }
    }

    [Fact]
    public void ASoundWithoutAPlaceSaysWhyItCannotMove()
    {
        PlayingSound sound = mixer.PlayEffect(Ear.CreateSteady());

        InvalidOperationException mistake = Assert.Throws<InvalidOperationException>(() => sound.MoveTo(Vector2.One));
        Assert.Contains("played without a place", mistake.Message);
    }

    [Fact]
    public void ChangesAfterTheEndTouchNoOtherSound()
    {
        PlayingSound old = space.PlayLoop(Ear.CreateSteady(), new SoundPlace(Vector2.Zero, Reach));
        old.Stop();
        ear.Listen(seconds: 0.1f);
        space.PlayLoop(Ear.CreateSteady(), new SoundPlace(Vector2.Zero, Reach));
        old.MoveTo(new Vector2(500f, 0f));
        old.ChangeVolume(0f);
        old.ChangePitch(2f);
        old.Stop();
        default(PlayingSound).MoveTo(Vector2.One);

        Assert.Equal(0.5f, ear.FindLoudness().Left, tolerance: 0.001f);
    }

    [Fact]
    public void ImpossibleNumbersAreRefused()
    {
        SoundPlace place = new(Vector2.Zero, Reach);
        PlayingSound sound = space.Play(Ear.CreateSteady(), place);

        Assert.Throws<ArgumentOutOfRangeException>(() => new SoundPlace(Vector2.Zero, reach: 0f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SoundPlace(new Vector2(float.NaN, 0f), Reach));
        Assert.Throws<ArgumentOutOfRangeException>(() => sound.MoveTo(new Vector2(float.PositiveInfinity, 0f)));
        Assert.Throws<ArgumentOutOfRangeException>(() => sound.ChangeVolume(1.5f));
        Assert.Throws<ArgumentOutOfRangeException>(() => sound.ChangePitch(0f));
        Assert.Throws<ArgumentOutOfRangeException>(() => space.Speed = 0f);
        Assert.Throws<ArgumentOutOfRangeException>(() => space.MetersPerUnit = 0f);
        Assert.Throws<ArgumentOutOfRangeException>(() => space.PitchOfMovement = -1f);
        Assert.Throws<ArgumentOutOfRangeException>(() => space.MoveListener(new Vector2(float.NaN, 0f)));
        Assert.Throws<ArgumentOutOfRangeException>(() => space.Play(Ear.CreateSteady(), place, volume: 2f));
        Assert.Throws<ArgumentException>(() => space.AddDoor(null, null, Vector2.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SoundRoom(new SoundRoomSettings { Size = 0f, Hardness = 0f, Strength = 0f }));
    }

    [Fact]
    public void AFullHouseMakesNoGarbage()
    {
        SoundRoom[] roomsOfHouse =
        [
            new(new SoundRoomSettings { Size = 4f, Hardness = 0.3f, Strength = 0.4f }),
            new(new SoundRoomSettings { Size = 20f, Hardness = 0.6f, Strength = 0.6f }),
        ];
        SoundDoor door = space.AddDoor(roomsOfHouse[0], roomsOfHouse[1], Vector2.Zero);
        MusicDip dip = new() { Volume = 0.2f, SecondsDown = 0.05f, SecondsHeld = 0.1f, SecondsUp = 0.2f };
        Sound tone = Ear.CreateTone(300);
        PlayingSound[] loops = [.. Enumerable.Range(0, 32).Select(index => space.PlayLoop(tone, new SoundPlace(new Vector2(index, 3f), Reach)))];
        float[] output = new float[1600];

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int step = 0; step < 60; step++)
            {
                SoundRoom room = roomsOfHouse[step / 10 % 2];
                space.ListenerRoom = room;
                space.MoveListener(new Vector2(step * 0.1f, 1f));
                space.Filter = step % 20 < 10 ? SoundFilter.UnderWater : null;
                door.Openness = step / 60f;
                space.StepBack(dip);
                space.Play(tone, new SoundPlace(new Vector2(step, 0f), Reach, room) { Filter = SoundFilter.OldRadio });

                foreach (PlayingSound loop in loops)
                {
                    loop.MoveTo(new Vector2(step * 0.2f, 3f));
                }

                mixer.Mix(output);
            }
        });
    }
}
