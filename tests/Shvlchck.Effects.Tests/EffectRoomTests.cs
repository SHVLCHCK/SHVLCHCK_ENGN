// 261229_code
// 261229_documentation
using System.Numerics;
using System.Text;
using Shvlchck.Core;

namespace Shvlchck.Effects.Tests;

/// <summary>Reads and checks rooms, filters and movements, which say how a sound is heard.</summary>
public sealed class EffectRoomTests
{
    private const string Room = "\"room\": { \"size\": 12, \"hardness\": 0.7, \"strength\": 0.5 }";
    private const string Filter = "\"filter\": { \"kind\": \"wall\" }";
    private const string Bee = "\"sound\": { \"kind\": \"buzz\" }";
    private const string Pass = "\"movement\": { \"kind\": \"pass\", \"distance\": 5, \"speed\": 20, \"reach\": 100 }";

    [Theory]
    [InlineData(Room)]
    [InlineData(Filter)]
    [InlineData(Bee + ", " + Filter)]
    [InlineData(Bee + ", " + Pass)]
    [InlineData(Bee + ", \"movement\": { \"kind\": \"still\", \"distance\": 5, \"reach\": 100 }")]
    public void AFileWithoutAnythingToSeeIsOnlyHeard(string groups)
    {
        byte[] contents = Write(groups);

        Assert.Empty(EffectChecker.Check(contents, "test.json", otherFiles: null));
        Assert.True(EffectText.ReadAsWritten(contents).IsOnlyHeard);
    }

    [Theory]
    [InlineData(Room + ", " + Bee, "'room' has to be alone in its file")]
    [InlineData(Room + ", " + Filter, "'room' has to be alone in its file")]
    [InlineData(Filter + ", " + Pass, "'movement' needs a 'sound' that moves")]
    [InlineData("\"parts\": [ { \"id\": \"jolt\", \"kind\": \"feel\", \"shake\": 0.03, \"seconds\": 0.1 } ], " + Room, "'room' is only for a file that is only heard")]
    [InlineData("\"room\": { \"size\": 500, \"hardness\": 0.7, \"strength\": 0.5 }", "'room.size' is 500")]
    [InlineData("\"filter\": { \"kind\": \"wall\", \"low\": 900, \"high\": 500 }", "'filter.low' is not lower than 'filter.high'")]
    [InlineData(Bee + ", \"movement\": { \"kind\": \"wander\", \"distance\": 5, \"reach\": 100 }", "has no 'speed', which \"wander\" needs")]
    [InlineData(Bee + ", \"movement\": { \"kind\": \"still\", \"distance\": 5, \"speed\": 2, \"reach\": 100 }", "changes nothing for \"still\"")]
    [InlineData(Bee + ", \"movement\": { \"kind\": \"still\", \"distance\": 5, \"reach\": 4 }", "is not more than 'distance'")]
    [InlineData("\"strength\": 2, " + Room, "'strength'")]
    [InlineData("\"speed\": 2, " + Filter, "'speed'")]
    public void AMistakeIsExplained(string groups, string expected)
    {
        Assert.Contains(expected, EffectSamples.FindMistake(Encoding.UTF8.GetString(Write(groups))));
    }

    [Theory]
    [InlineData(Room)]
    [InlineData(Filter)]
    public void OnlyASoundCanBeNamedAsASound(string groups)
    {
        const string Bang = """, { "id": "bang", "kind": "sound", "file": "effects/bang.json" }""";
        ShelfEffect effect = EffectShelf.Create(
            "effects/hits/test.json", Encoding.UTF8.GetBytes(EffectSamples.Write(EffectSamples.Sparks + Bang)));

        Assert.Single(EffectShelf.FindWrongSounds(effect, _ => Write(groups)));
    }

    [Fact]
    public void AControlChangesARoomWithinItsLimits()
    {
        const string Control = """
            "controls": [ { "name": "Size", "about": "How large.", "most": 10, "changes": ["room.size"], "value": 10 } ],
            """;
        byte[] contents = Write(Control + Room);

        Assert.Empty(EffectChecker.Check(contents, "test.json", otherFiles: null));
        Assert.Equal(100f, EffectText.Adjust(contents, ArtStyleName.Realistic).Room!.Size);
    }

    [Fact]
    public void SomethingThatPassesIsAsFastAndAsCloseAsItsFileSays()
    {
        SoundMovement movement = Create(MovementKind.Pass, distance: 5f, speed: 20f);
        Vector2 start = movement.Find(0f);

        Assert.True(start.X < 0f && start.Length() > movement.Reach);
        Assert.Equal(20f, movement.Find(1f).X - start.X, 0.01f);
        Assert.Equal(5f, Enumerable.Range(0, 1000).Min(step => movement.Find(step * 0.01f).Length()), 0.01f);
    }

    [Fact]
    public void SomethingThatPassesGoesBackOnlyWhereNobodyHearsIt()
    {
        SoundMovement movement = Create(MovementKind.Pass, distance: 5f, speed: 20f);
        Vector2 last = movement.Find(0f);

        for (int step = 1; step < 3000; step++)
        {
            Vector2 next = movement.Find(step / 60f);
            Assert.True(Vector2.Distance(last, next) < 1f || (last.Length() > movement.Reach && next.Length() > movement.Reach));
            last = next;
        }
    }

    [Fact]
    public void SomethingInACircleStaysAsFarAway()
    {
        SoundMovement movement = Create(MovementKind.Circle, distance: 4f, speed: 2f);

        Assert.All(Enumerable.Range(0, 300), step => Assert.Equal(4f, movement.Find(step * 0.1f).Length(), 0.001f));
        Assert.Equal(2f, Vector2.Distance(movement.Find(1f), movement.Find(1.01f)) / 0.01f, 0.02f);
    }

    [Fact]
    public void SomethingThatWandersStaysNearAndIsAboutAsFastAsItsFileSays()
    {
        SoundMovement movement = Create(MovementKind.Wander, distance: 3f, speed: 2f);
        List<Vector2> places = [.. Enumerable.Range(0, 6000).Select(step => movement.Find(step / 60f))];
        float averageSpeed = places.Zip(places.Skip(1), Vector2.Distance).Average() * 60f;

        Assert.All(places, place => Assert.InRange(MathF.Max(MathF.Abs(place.X), MathF.Abs(place.Y)), 0f, 3f));
        Assert.InRange(averageSpeed, 1.2f, 2.8f);
        Assert.Equal(movement.Find(12.3f), Create(MovementKind.Wander, distance: 3f, speed: 2f).Find(12.3f));
    }

    private static SoundMovement Create(MovementKind kind, float distance, float speed)
    {
        return new SoundMovement(new MovementValues { Kind = kind, Distance = distance, Speed = speed, Reach = 100f });
    }

    private static byte[] Write(string groups)
    {
        return Encoding.UTF8.GetBytes($$"""
            {
              "formatVersion": 1,
              "name": "Test",
              "about": "For tests.",
              "theme": "sounds",
              "group": "Tests",
              "tags": [],
              "views": ["2d", "3d"],
              "style": "realistic",
              "colors": {},
              {{groups}}
            }
            """);
    }
}
