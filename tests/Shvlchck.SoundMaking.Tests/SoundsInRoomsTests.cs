// 270101_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SoundMaking.Tests;

/// <summary>Plays sounds that are made while they play in rooms, behind filters and from places.</summary>
public sealed class SoundsInRoomsTests
{
    private const int PartLength = 960;
    private const float Reach = 40f;

    private readonly SoundMixer mixer = new();
    private readonly SoundMaker maker;

    public SoundsInRoomsTests()
    {
        maker = new SoundMaker(mixer);
    }

    [Fact]
    public void AFireIsHeardWhereItIs()
    {
        OngoingSound fire = maker.Start(SoundMakerTests.CreateRecipe(SoundKind.Fire), new SoundPlace(new Vector2(-6f, 0f), Reach));
        (float left, float right) = FindSides(Mix(seconds: 2f));
        Assert.True(left > right + 6f, $"{left} decibels on the left and {right} on the right.");

        fire.MoveTo(new Vector2(6f, 0f));
        Mix(seconds: 0.5f);
        (left, right) = FindSides(Mix(seconds: 2f));
        Assert.True(right > left + 6f, $"{left} decibels on the left and {right} on the right.");

        fire.MoveTo(new Vector2(Reach + 1f, 0f));
        Mix(seconds: 1f);
        Assert.InRange(Recording.FindPeak(Mix(seconds: 0.5f)), 0f, 0.0001f);
        Assert.True(fire.IsPlaying);
    }

    [Fact]
    public void AStepIsSofterFartherAway()
    {
        SoundRecipe step = SoundMakerTests.CreateRecipe(SoundKind.Step);
        maker.Play(step, new SoundPlace(new Vector2(0f, 1f), Reach));
        float near = Recording.FindDecibels(Mix(seconds: 1f));
        maker.Play(step, new SoundPlace(new Vector2(0f, 20f), Reach));

        Assert.True(Recording.FindDecibels(Mix(seconds: 1f)) < near - 8f);
    }

    [Fact]
    public void ThunderIsMadeForItsDistance()
    {
        SoundRecipe thunder = SoundMakerTests.CreateRecipe(SoundKind.Thunder);
        maker.Play(thunder, new SoundPlace(new Vector2(0f, 300f), 100_000f));
        float near = Recording.FindBrightness(Mix(seconds: 3f));
        Mix(seconds: 30f);
        maker.Play(thunder, new SoundPlace(new Vector2(0f, 8000f), 100_000f));

        Assert.True(Recording.FindBrightness(Mix(seconds: 3f)) < near / 2f);
    }

    [Fact]
    public void ASoundWithItsOwnFilterIsDullerThanWithout()
    {
        SoundRecipe open = CreateRecipe(new FilterValues { Kind = FilterKind.Radio, Strength = 0f });
        SoundRecipe wall = CreateRecipe(new FilterValues { Kind = FilterKind.Wall });

        Assert.True(FindBrightness(wall) < FindBrightness(open) / 2f);

        static float FindBrightness(SoundRecipe recipe)
        {
            SoundMixer ownMixer = new();
            new SoundMaker(ownMixer).Start(recipe, SoundPlace.Everywhere);
            float[] output = new float[PartLength * 100];
            ownMixer.Mix(output);
            return Recording.FindBrightness(output);
        }
    }

    [Fact]
    public void AFilterOfTheGameReplacesTheOneOfTheFile()
    {
        SoundRecipe recipe = CreateRecipe(new FilterValues { Kind = FilterKind.Wall });
        maker.Start(recipe, SoundPlace.Everywhere with { Filter = new SoundFilter { Volume = 0f } });
        Mix(seconds: 0.5f);

        Assert.InRange(Recording.FindPeak(Mix(seconds: 0.5f)), 0f, 0.0001f);
    }

    [Theory]
    [InlineData(FilterKind.Wall)]
    [InlineData(FilterKind.Water)]
    [InlineData(FilterKind.Radio)]
    [InlineData(FilterKind.Telephone)]
    public void TheValuesOfAFileReplaceTheUsualOnes(FilterKind kind)
    {
        SoundFilter filter = FilterMaker.Create(new FilterValues { Kind = kind, Low = 200f, High = 3000f, Grit = 0.3f, Volume = 0.4f });

        Assert.Equal((200f, 3000f, 0.3f, 0.4f), (filter.Low, filter.High, filter.Grit, filter.Volume));
        Assert.Equal(new SoundFilter(), FilterMaker.Create(new FilterValues { Kind = kind, Strength = 0f }));
    }

    [Fact]
    public void PlayAndStartWithAPlaceAreForDifferentSounds()
    {
        SoundPlace place = new(Vector2.One, Reach);

        Assert.Throws<ArgumentException>(() => maker.Play(SoundMakerTests.CreateRecipe(SoundKind.Rain), place));
        Assert.Throws<ArgumentException>(() => maker.Start(SoundMakerTests.CreateRecipe(SoundKind.Step), place));
    }

    [Fact]
    public void ASoundWithoutAPlaceCannotBeMoved()
    {
        OngoingSound rain = maker.Start(SoundMakerTests.CreateRecipe(SoundKind.Rain));

        Assert.Throws<InvalidOperationException>(() => rain.MoveTo(Vector2.One));
    }

    [Fact]
    public void PlayingAndMovingMakeNoGarbage()
    {
        SoundRecipe step = SoundMakerTests.CreateRecipe(SoundKind.Step);
        mixer.Space.ListenerRoom = new SoundRoom(new SoundRoomSettings { Size = 10f, Hardness = 0.7f, Strength = 0.5f });
        OngoingSound bee = maker.Start(SoundMakerTests.CreateRecipe(SoundKind.Buzz), new SoundPlace(Vector2.One, Reach));
        float[] output = new float[PartLength];

        GarbageCheck.AssertMakesNone(() =>
        {
            for (int count = 0; count < 60; count++)
            {
                bee.MoveTo(new Vector2(count * 0.1f, 1f));
                maker.Play(step, new SoundPlace(new Vector2(-1f, count * 0.1f), Reach));
                mixer.Mix(output);
            }
        });
    }

    private float[] Mix(float seconds)
    {
        float[] output = new float[(int)(seconds * SoundMixer.SamplesPerSecond) * SoundMixer.ChannelCount];
        mixer.Mix(output);
        return output;
    }

    private static (float Left, float Right) FindSides(float[] samples)
    {
        return (FindSide(0), FindSide(1));

        float FindSide(int side)
        {
            return Recording.FindDecibels([.. samples.Where((_, index) => index % SoundMixer.ChannelCount == side)]);
        }
    }

    private static SoundRecipe CreateRecipe(FilterValues filter)
    {
        return new SoundRecipe("test.json", SoundMakerTests.CreateFile(SoundKind.Rain) with { Filter = filter });
    }
}
