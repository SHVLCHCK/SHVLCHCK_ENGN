// 261230_code
// 261230_documentation
using System.Numerics;
using System.Text.Json.Nodes;
using Shvlchck.Engine;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Plays the example of the guide for waves, bosses, things that are left behind, and weapons.</summary>
public sealed class RoundGameTests : IDisposable
{
    private readonly GuideGameData folder = new("round-game");

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void ARoundGoesFromTheRatsToBothStagesOfTheBoarAndBeginsAgain()
    {
        using HeadlessGame<RoundGame> game = HeadlessGame.Start(start => new RoundGame(start), seed: 3, data: folder.Data);
        List<string> seen = [];

        for (int step = 0; step < 240 * 60 && !(seen.Count > 2 && seen[^1] == "wave 0"); step++)
        {
            JsonNode state = JsonNode.Parse(game.GetState().ToJson())!;
            string now = Describe(state);

            if (seen.Count == 0 || seen[^1] != now)
            {
                seen.Add(now);
            }

            game.Play(Choose(state));
        }

        Assert.True(seen.Count > 4, string.Join(", ", seen));
        Assert.Equal(["wave 0", "wave 1", "boar in stage 0", "boar in stage 1", "boar is beaten", "wave 2"], seen.Distinct());
        Assert.Equal("wave 0", seen[^1]);
    }

    [Fact]
    public void TheSlingFiresByItself()
    {
        using HeadlessGame<RoundGame> game = HeadlessGame.Start(start => new RoundGame(start), data: folder.Data);
        bool hasFired = false;

        for (int step = 0; step < 600 && !hasFired; step++)
        {
            game.Play("wait 1 step");
            hasFired = JsonNode.Parse(game.GetState().ToJson())!["fight"]!["shots"]?.AsArray().Count > 0;
        }

        Assert.True(hasFired);
    }

    private static string Describe(JsonNode state)
    {
        JsonNode? boar = FindBoar(state);
        return boar is null ? $"wave {state["waves"]!["wave"]}"
            : (string?)boar["doing"] == "beaten" ? "boar is beaten" : $"boar in stage {boar["stage"]}";
    }

    private static JsonNode? FindBoar(JsonNode state)
    {
        return state["fight"]!["fighters"]!.AsArray().FirstOrDefault(fighter => (string?)fighter!["name"] == "old-boar");
    }

    /// <summary>Hits whoever is near, goes to an open boar, and steps out of the way of its charge.</summary>
    private static string Choose(JsonNode state)
    {
        const float Reach = 1.4f;
        JsonArray fighters = state["fight"]!["fighters"]!.AsArray();
        Vector2 hero = ReadPlace(fighters.Single(fighter => (string?)fighter!["name"] == "hero")!, "feet");
        JsonNode? boar = FindBoar(state);

        if (boar is not null)
        {
            Vector2 way = ReadPlace(boar, "feet") - hero;
            Vector2 aim = ReadPlace(boar, "aim");
            string doing = (string)boar["doing"]!;

            if (doing == "dash" || (doing == "warn" && (float)boar["partProgress"]! > 0.6f))
            {
                Vector2 aside = new(-aim.Y, aim.X);
                float side = Vector2.Dot(aside, -way) >= 0f ? 1f : -1f;
                side = hero.Y < 2.5f ? MathF.Sign(aside.Y) : hero.Y > 8f ? -MathF.Sign(aside.Y) : side;
                return Go(aside * side, isSwinging: false);
            }

            if ((string?)boar["move"] == "stunned")
            {
                return Go(way, isSwinging: way.Length() < Reach + 0.4f);
            }
        }

        Vector2[] rats = [.. fighters.Where(fighter => (string?)fighter!["name"] == "rat").Select(rat => ReadPlace(rat!, "feet") - hero)];
        Vector2 nearest = rats.OrderBy(rat => rat.Length()).FirstOrDefault();
        return rats.Length > 0 && nearest.Length() < Reach + 0.3f ? Go(nearest, isSwinging: true) : "wait 1 step";
    }

    private static string Go(Vector2 way, bool isSwinging)
    {
        List<string> keys = [];

        if (MathF.Abs(way.X) > 0.3f * way.Length())
        {
            keys.Add(way.X > 0f ? "move-right" : "move-left");
        }

        if (MathF.Abs(way.Y) > 0.3f * way.Length())
        {
            keys.Add(way.Y > 0f ? "move-up" : "move-down");
        }

        if (isSwinging)
        {
            keys.Add("swing");
        }

        // One step without the keys lets the next swing count as a new press.
        return keys.Count == 0 ? "wait 1 step" : $"hold {string.Join(" and ", keys)} for 3 steps\nwait 1 step";
    }

    private static Vector2 ReadPlace(JsonNode fighter, string name)
    {
        JsonNode place = fighter[name]!;
        return new Vector2((float)place["x"]!, (float)place["y"]!);
    }
}
