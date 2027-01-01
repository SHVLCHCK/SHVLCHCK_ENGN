// 270101_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Audio.Tests;

/// <summary>Listens to rooms, doors and filters.</summary>
public sealed class RoomTests
{
    private const float Reach = 40f;

    private readonly SoundMixer mixer = new();
    private readonly SoundSpace space;
    private readonly Ear ear;

    private readonly SoundRoom hall = CreateRoom(size: 12f, hardness: 0.6f);
    private readonly SoundRoom chamber = CreateRoom(size: 3f, hardness: 0.2f);

    public RoomTests()
    {
        space = mixer.Space;
        ear = new Ear(mixer);
    }

    public static TheoryData<float, float, float?> Rooms =>
        new()
        {
            { 1f, 0f, null },
            { 1f, 1f, null },
            { 3f, 0.3f, null },
            { 3f, 0.7f, 40f },
            { 15f, 0.6f, null },
            { 100f, 1f, 200f },
        };

    [Theory]
    [MemberData(nameof(Rooms))]
    public void AnEchoDiesAwayAsWorkedOutAndNeverGrows(float size, float hardness, float? length)
    {
        SoundRoomSettings settings = new() { Size = size, Hardness = hardness, Strength = 1f, Length = length };
        float[] echo = MakeEcho(settings, seconds: 6f);
        float worked = RoomAcoustics.Create(settings).Seconds;
        int window = Math.Max(1200, (int)(worked * Ear.Rate / 6f));
        float loudest = float.NegativeInfinity;
        List<float> decibels = [];

        for (int begin = 0; begin + window <= echo.Length && decibels.LastOrDefault(0f) > -90f; begin += window)
        {
            decibels.Add(Ear.FindDecibels(echo.AsSpan(begin, window)));
            loudest = MathF.Max(loudest, decibels[^1]);
        }

        // The first and the second part still fill the room.
        for (int index = 3; index < decibels.Count; index++)
        {
            Assert.True(decibels[index] < loudest, $"Part {index} is as loud as the loudest one.");
        }

        Assert.All(echo, sample => Assert.InRange(sample, -1f, 1f));
        Assert.Equal(worked, FindSecondsToThousandth(echo, worked), tolerance: (worked * 0.15f) + 0.03f);
    }

    [Fact]
    public void HardAndLargeRoomsEchoLonger()
    {
        float small = FindSeconds(3f, 0.3f);

        Assert.InRange(small, 0.15f, 0.5f);
        Assert.InRange(FindSeconds(20f, 0.55f), 2f, 6f);
        Assert.True(FindSeconds(3f, 0.8f) > small);
        Assert.True(FindSeconds(12f, 0.3f) > small);

        static float FindSeconds(float size, float hardness)
        {
            return RoomAcoustics.Create(new SoundRoomSettings { Size = size, Hardness = hardness, Strength = 1f }).Seconds;
        }
    }

    [Theory]
    [MemberData(nameof(Rooms))]
    public void ASteadyNoiseInAStrongRoomEchoesAboutAsLoudAsItself(float size, float hardness, float? length)
    {
        RoomEcho echo = new();
        echo.Begin(new SoundRoomSettings { Size = size, Hardness = hardness, Strength = 1f, Length = length });
        ToneFilter lowTones = default;
        lowTones.Set(500f, ToneFilter.Even);
        Random random = new(5);
        float[] noise = new float[Ear.Rate * 12];
        float[] heard = new float[noise.Length];

        for (int index = 0; index < noise.Length; index++)
        {
            noise[index] = lowTones.TakeLow(random.NextSingle() - 0.5f);
            heard[index] = echo.Step(noise[index]).Left;
        }

        // A very small and soft room swallows almost everything before it comes back.
        int settled = noise.Length * 2 / 3;
        float least = size <= 1f && hardness == 0f ? -25f : -5f;
        Assert.InRange(Ear.FindDecibels(heard.AsSpan(settled)) - Ear.FindDecibels(noise.AsSpan(settled)), least, 3f);
    }

    [Fact]
    public void ASoundInTheNextRoomComesFromTheDoor()
    {
        // The way goes 6 to the right and then 8 up.
        space.ListenerRoom = chamber;
        space.AddDoor(chamber, hall, new Vector2(6f, 0f));
        space.PlayLoop(Ear.CreateSteady(), new SoundPlace(new Vector2(6f, 8f), Reach, hall));
        SoundRoom silent = CreateRoom(size: 3f, hardness: 0f, strength: 0f);
        chamber.Settings = silent.Settings;

        float farness = 14f / Reach;
        float detour = 14f - 10f;
        float corner = 1f - (0.5f * detour / (detour + 1.5f));
        float near = 0.5f * corner * (1f - farness) / (1f + (4f * farness));
        (float left, float right) = ear.FindLoudness();

        Assert.Equal(near, right, tolerance: 0.001f);
        Assert.Equal(near * (1f - (0.9f * 6f / 6.5f)), left, tolerance: 0.001f);
    }

    [Fact]
    public void WithoutADoorNothingIsHeard()
    {
        PlayingSound sound = space.PlayLoop(Ear.CreateSteady(), new SoundPlace(Vector2.One, Reach, hall));
        Assert.Equal((0f, 0f), ear.FindLoudness());
        Assert.True(sound.IsPlaying);

        space.AddDoor(null, hall, Vector2.Zero);
        Assert.True(ear.FindLoudness().Left > 0.1f);
        space.RemoveDoors();
        Assert.InRange(ear.FindLoudness().Left, 0f, 0.0001f);
    }

    [Fact]
    public void ASoundFindsTheShortestWayThroughSeveralDoors()
    {
        SoundRoom corridor = CreateRoom(size: 2f, hardness: 0.5f);
        SoundRoom lost = CreateRoom(size: 2f, hardness: 0.5f);
        DoorWays ways = new();
        ways.Add(new SoundDoor(space, null, corridor, new Vector3(10f, 0f, 0f)));
        ways.Add(new SoundDoor(space, corridor, hall, new Vector3(10f, 5f, 0f)));
        ways.Add(new SoundDoor(space, hall, null, new Vector3(-40f, 5f, 0f)));
        ways.Update(Vector3.Zero, newListenerRoom: null);

        Assert.True(ways.TryFindRoute(new Vector3(13f, 9f, 0f), hall, out SoundRoute route));
        Assert.Equal(20f, route.Length, tolerance: 0.001f);
        Assert.Equal(new Vector3(10f, 0f, 0f), route.ComesFrom);
        Assert.False(ways.TryFindRoute(Vector3.Zero, lost, out _));
    }

    [Fact]
    public void AClosedDoorLetsLittleThrough()
    {
        SoundDoor door = space.AddDoor(null, hall, new Vector2(0f, 2f));
        space.PlayLoop(Ear.CreateTone(1500), new SoundPlace(new Vector2(0f, 4f), Reach, hall));
        ear.Listen();
        float open = Ear.FindDecibels(ear.Listen());
        door.Openness = 0f;
        ear.Listen();
        float closed = Ear.FindDecibels(ear.Listen());

        Assert.InRange(closed, open - 40f, open - 18f);
    }

    [Fact]
    public void NothingClicksWhenADoorIsPassedOrARoomChanges()
    {
        SoundDoor door = space.AddDoor(chamber, hall, Vector2.Zero);
        space.ListenerRoom = hall;
        space.PlayLoop(Ear.CreateTone(200, loudness: 0.4f), new SoundPlace(new Vector2(-2f, 0.5f), Reach, hall));
        ear.Listen(seconds: 3f);
        float steady = Ear.FindLargestJump(ear.Listen());

        float[] walk = ear.ListenWhile(seconds: 4f, time =>
        {
            float x = 3f * MathF.Sin(time * 3f);
            space.MoveListener(new Vector2(x, 0f));
            space.ListenerRoom = x < 0f ? hall : chamber;
            door.Openness = (int)(time * 4f) % 3 == 0 ? 0.3f : 1f;
            hall.Settings = hall.Settings with { Size = 8f + ((int)(time * 6f) % 3) };
        });

        Assert.InRange(Ear.FindLargestJump(walk), 0f, steady * 1.6f);
        Assert.InRange(Ear.FindLargestJump(walk), 0f, 0.4f * MathF.Tau * 200f / Ear.Rate * 2.5f);
    }

    [Fact]
    public void TheEchoOfARoomIsLeftBehind()
    {
        space.ListenerRoom = CreateRoom(size: 40f, hardness: 0.9f, strength: 1f);
        space.Play(Ear.CreateTone(300), new SoundPlace(Vector2.Zero, Reach, space.ListenerRoom));
        ear.Listen(seconds: 1.5f);
        Assert.True(Ear.FindDecibels(ear.Listen(seconds: 0.1f)) > -45f);

        space.ListenerRoom = null;
        ear.Listen(seconds: 0.6f);
        Assert.All(ear.Listen(), sample => Assert.Equal(0f, sample));
    }

    public static TheoryData<string, int, float, float> Tones =>
        new()
        {
            { "wall", 100, -7f, -3f },
            { "wall", 3000, -60f, -30f },
            { "water", 200, -5f, 0f },
            { "water", 3000, -60f, -35f },
            { "radio", 100, -30f, -5f },
            { "radio", 1000, -6f, 6f },
            { "radio", 10_000, -40f, -8f },
            { "telephone", 100, -45f, -20f },
            { "telephone", 1300, -8f, 3f },
            { "telephone", 10_000, -50f, -15f },
        };

    [Theory]
    [MemberData(nameof(Tones))]
    public void AFilterTakesTheTonesItShould(string name, int hertz, float least, float most)
    {
        Sound tone = Ear.CreateTone(hertz, loudness: 0.3f);
        SoundMixer whole = new();
        whole.Space.Filter = FindFilter(name);
        whole.PlayLoop(tone);
        space.PlayLoop(tone, SoundPlace.Everywhere with { Filter = FindFilter(name) });
        float before = Ear.FindDecibels([.. Enumerable.Repeat(0.3f / MathF.Sqrt(2f), 2)]);

        foreach (Ear listener in (Ear[])[ear, new Ear(whole)])
        {
            listener.Listen();
            Assert.InRange(Ear.FindDecibels(listener.Listen()) - before, least, most);
        }
    }

    [Fact]
    public void AFilterForAllComesAndGoesWithoutAClickAndLeavesNothingBehind()
    {
        SoundMixer without = new();
        Sound tone = Ear.CreateTone(200);
        without.PlayLoop(tone);
        mixer.PlayLoop(tone);
        ear.Listen();
        new Ear(without).Listen();
        float steady = 0.5f * MathF.Tau * 200f / Ear.Rate;

        float[] changing = ear.ListenWhile(seconds: 2f, time => space.Filter = (int)(time * 5f) % 2 == 0 ? SoundFilter.UnderWater : null);
        new Ear(without).ListenWhile(seconds: 2f, _ => { });
        Assert.InRange(Ear.FindLargestJump(changing), 0f, steady * 1.2f);

        space.Filter = null;
        Assert.False(ear.Listen(seconds: 0.1f).AsSpan().SequenceEqual(new Ear(without).Listen(seconds: 0.1f)));
        ear.Listen(seconds: 1f);
        new Ear(without).Listen(seconds: 1f);
        Assert.True(ear.Listen().AsSpan().SequenceEqual(new Ear(without).Listen()));
    }

    [Fact]
    public void AFilterCanBeWeaker()
    {
        SoundFilter half = SoundFilter.BehindWall.AtStrength(0.5f);

        Assert.Equal(MathF.Sqrt(420f * 20_000f), half.High, tolerance: 1f);
        Assert.Equal(new SoundFilter(), SoundFilter.OldRadio.AtStrength(0f));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SoundFilter { Low = 0f });
        Assert.Throws<ArgumentOutOfRangeException>(() => SoundFilter.OldRadio.AtStrength(2f));
    }

    private static SoundFilter FindFilter(string name)
    {
        return name switch
        {
            "wall" => SoundFilter.BehindWall,
            "water" => SoundFilter.UnderWater,
            "radio" => SoundFilter.OldRadio,
            _ => SoundFilter.Telephone,
        };
    }

    private static SoundRoom CreateRoom(float size, float hardness, float strength = 0.6f)
    {
        return new SoundRoom(new SoundRoomSettings { Size = size, Hardness = hardness, Strength = strength });
    }

    /// <summary>Makes what comes back from the walls after a single sample.</summary>
    private static float[] MakeEcho(SoundRoomSettings settings, float seconds)
    {
        RoomEcho echo = new();
        echo.Begin(settings);
        float[] heard = new float[(int)(seconds * Ear.Rate)];

        for (int index = 0; index < heard.Length; index++)
        {
            heard[index] = echo.Step(index == 0 ? 1f : 0f).Left;
        }

        return heard;
    }

    /// <summary>
    /// Finds the time in which low tones get down to a thousandth. What is still to come after each moment falls evenly, so two moments
    /// are enough.
    /// </summary>
    private static float FindSecondsToThousandth(float[] echo, float about)
    {
        float[] low = new float[echo.Length];
        ToneFilter filter = default;
        filter.Set(400f, ToneFilter.Even);

        for (int index = 0; index < echo.Length; index++)
        {
            low[index] = filter.TakeLow(filter.TakeLow(echo[index]));
        }

        int first = (int)(0.15f * about * Ear.Rate);
        int second = Math.Min((int)(0.55f * about * Ear.Rate), echo.Length * 2 / 3);
        float fallen = Rest(first) - Rest(second);
        return 60f / fallen * (second - first) / Ear.Rate;

        float Rest(int from)
        {
            float power = 0f;

            for (int index = low.Length - 1; index >= from; index--)
            {
                power += low[index] * low[index];
            }

            return 10f * MathF.Log10(power + 1e-20f);
        }
    }
}
