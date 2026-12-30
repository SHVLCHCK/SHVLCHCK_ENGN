// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Tests;

public sealed class TimeOfDayTests
{
    private const float MinuteInHours = 1f / 60f;

    private readonly TimeOfDay day = new();

    [Theory]
    [InlineData(12f, 55f)]
    [InlineData(6f, 0f)]
    [InlineData(18f, 0f)]
    [InlineData(0f, -55f)]
    public void TheSunStandsAsHighAsTheTimeSays(float hours, float degrees)
    {
        GoTo(hours);

        Assert.Equal(degrees, day.SunHeightDegrees, 0.01f);
        Assert.Equal(degrees, new TimeOfDay { Hours = day.Hours }.SunHeightDegrees, 0.01f);
    }

    [Fact]
    public void SomebodyWhoLooksAtTheSunSeesItRiseOnTheLeftAndSetOnTheRight()
    {
        // At noon it is in front of a viewer who looks along -Z.
        day.SunriseDegrees = 180f;

        GoTo(6.01f);
        Assert.Equal(-1f, FindTowardSun().X, 0.01f);
        GoTo(12f);
        Assert.True(FindTowardSun().Z < -0.5f);
        GoTo(17.99f);
        Assert.Equal(1f, FindTowardSun().X, 0.01f);
    }

    [Fact]
    public void NothingJumpsOnItsWayThroughTheDay()
    {
        const float MostChange = 0.03f;
        Look before = GoTo(0f);

        for (int minute = 1; minute <= 24 * 60; minute++)
        {
            Look now = GoTo(minute * MinuteInHours);

            Assert.InRange(now.FindLargestDifference(before), 0f, MostChange);
            before = now;
        }
    }

    [Fact]
    public void ADayEndsAsItBegan()
    {
        Look beginning = GoTo(0f);

        Assert.Equal(0f, GoTo(24f).FindLargestDifference(beginning), 0.0001f);
        Assert.InRange(GoTo(23.999f).FindLargestDifference(beginning), 0f, 0.001f);
    }

    [Theory]
    [InlineData(6f)]
    [InlineData(18f)]
    public void TheSunAndTheMoonTakeTurnsWhileBothHaveNoLight(float hours)
    {
        GoTo(hours - 0.001f);
        Vector3 before = day.Light.Direction;
        Assert.Equal(0f, day.Light.Strength, 0.0001f);

        GoTo(hours + 0.001f);
        Assert.Equal(0f, day.Light.Strength, 0.0001f);
        Assert.Equal(-1f, Vector3.Dot(before, day.Light.Direction), 0.001f);
    }

    [Fact]
    public void TheLightAlwaysComesFromAbove()
    {
        for (int minute = 0; minute < 24 * 60; minute += 7)
        {
            GoTo(minute * MinuteInHours);
            Assert.True(day.Light.Direction.Y <= 0.0001f, $"At {day.Hours} hours the light comes from below.");
        }
    }

    [Fact]
    public void StarsAreSeenOnlyAtNight()
    {
        Assert.Equal(0f, GoTo(12f).Stars);
        Assert.True(GoTo(0f).Stars > 0.9f);
    }

    [Fact]
    public void ANewMoonGivesNoLight()
    {
        day.Sky.Moon!.Phase = 0f;
        GoTo(0f);
        Assert.Equal(0f, day.Light.Strength, 0.0001f);

        day.Sky.Moon.Phase = 0.5f;
        GoTo(0f);
        Assert.True(day.Light.Strength > 0.1f);
    }

    [Fact]
    public void ThickCloudsTakeTheLightOfTheSun()
    {
        float clear = GoTo(12f).Light;
        day.Sky.Clouds = new SkyClouds { Cover = 0.4f };
        Assert.Equal(clear, GoTo(12f).Light);

        day.Sky.Clouds.Cover = 1f;
        Assert.True(GoTo(12f).Light < clear * 0.7f);
    }

    [Fact]
    public void StepsGoOverMidnight()
    {
        day.Hours = 23f;
        day.SecondsPerDay = 24f;

        day.Step(2f);

        Assert.Equal(1f, day.Hours, 0.001f);
        Assert.Equal(2f, day.Seconds);

        // Half of the way from 23 to 1 is midnight, when the sun is lowest and would shine up.
        day.Update(blend: 0.5f);
        Assert.Equal(MathF.Sin(float.DegreesToRadians(55f)), day.Sky.Sun!.Direction.Y, 0.001f);
    }

    [Fact]
    public void WithoutALengthTheTimeStandsStill()
    {
        day.Step(100f);

        Assert.Equal(12f, day.Hours);
        Assert.Equal(100f, day.Seconds);
    }

    [Fact]
    public void ItFollowsAClock()
    {
        day.SetClock(new TimeOnly(17, 30));

        Assert.Equal(17.5f, day.Hours, 0.001f);
    }

    [Theory]
    [InlineData(-1f, 23f)]
    [InlineData(25f, 1f)]
    [InlineData(-0.0000001f, 0f)]
    public void HoursBeyondTheDayGoAround(float given, float expected)
    {
        day.Hours = given;

        Assert.Equal(expected, day.Hours, 0.001f);
        Assert.InRange(day.Hours, 0f, 23.99999f);
    }

    [Fact]
    public void WrongValuesAreRefused()
    {
        Assert.Throws<ArgumentException>(() => day.Hours = float.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => day.SecondsPerDay = -1f);
        Assert.Throws<ArgumentException>(() => day.NoonDegrees = 91f);
        Assert.Throws<ArgumentOutOfRangeException>(() => day.Step(-1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => day.Update(1.5f));
        Assert.Throws<ArgumentNullException>(() => day.Use(null!));
    }

    [Fact]
    public void ALightTurnsAroundTheSameAxisAllDay()
    {
        GoTo(8f);
        Vector3 axis = day.Light.TurnAxis!.Value;
        Assert.Equal(0f, Vector3.Dot(axis, day.Light.Direction), 0.001f);

        GoTo(15f);
        Assert.Equal(0f, Vector3.Distance(axis, day.Light.TurnAxis!.Value), 0.0001f);
        Assert.Equal(0f, Vector3.Dot(axis, day.Light.Direction), 0.001f);
    }

    private Look GoTo(float hours)
    {
        day.Hours = hours;
        day.Update();
        return new Look(
            day.Sky.TopColor, day.Sky.HorizonColor, day.Sky.GroundColor, day.Light.AmbientColor, day.Mood.Tint, day.Light.Strength,
            day.Light.AmbientStrength, day.Sky.Stars!.Brightness, day.Sky.Moon!.Brightness, day.Mood.Colorfulness);
    }

    private Vector3 FindTowardSun()
    {
        return -day.Sky.Sun!.Direction;
    }

    /// <summary>Everything that could jump, apart from directions.</summary>
    private sealed record Look(
        Color Top, Color Horizon, Color Ground, Color Ambient, Color Tint, float Light, float AmbientLight, float Stars, float Moon, float Colorfulness)
    {
        public float FindLargestDifference(Look other)
        {
            float colors = new[] { (Top, other.Top), (Horizon, other.Horizon), (Ground, other.Ground), (Ambient, other.Ambient), (Tint, other.Tint) }
                .Max(pair => FindDifference(pair.Item1, pair.Item2));
            float numbers = new[] { Light - other.Light, AmbientLight - other.AmbientLight, Stars - other.Stars, Moon - other.Moon, Colorfulness - other.Colorfulness }
                .Max(MathF.Abs);
            return MathF.Max(colors, numbers);
        }

        private static float FindDifference(Color one, Color other)
        {
            return MathF.Max(MathF.Abs(one.Red - other.Red), MathF.Max(MathF.Abs(one.Green - other.Green), MathF.Abs(one.Blue - other.Blue)));
        }
    }
}
