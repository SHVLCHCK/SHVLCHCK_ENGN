// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Spaces.Tests;

/// <summary>Starts the real game with its real data and without a window.</summary>
internal static class SpaceGames
{
    /// <summary>The folder with the code and the data.</summary>
    public static readonly string Source = Path.Combine(SavedSchema.FindRepository(), "games/Spaces/src");

    /// <summary>The actions that take the player out of a space, for a script.</summary>
    public const string LeaveActions = "back-to-map and pause";

    /// <summary>The names of all spaces and subspaces that somebody has built.</summary>
    public static IEnumerable<string> BuiltNames =>
        SpaceList.Everything.Where(space => space.Create is not null).Select(space => space.Name);

    /// <param name="name">The space to begin in, or null for the map.</param>
    /// <param name="playerFiles">Where the settings are, or null for none.</param>
    /// <param name="canTakeScreenshots">Whether it can draw. Such a test belongs to the collection of <see cref="SavedPicture"/>.</param>
    public static HeadlessGame<SpacesGame> Start(string? name = null, PlayerFiles? playerFiles = null, bool canTakeScreenshots = false)
    {
        SpaceEntry? space = name is null ? null : SpaceList.Find(name) ?? throw new ArgumentException($"There is no space '{name}'.");

        if (name is not null)
        {
            RedPlaces.Use(name);
        }

        return HeadlessGame.Start(start => new SpacesGame(start, space), playerFiles: playerFiles, canTakeScreenshots: canTakeScreenshots);
    }

    /// <summary>Gives the space where the player is.</summary>
    public static T Get<T>(this HeadlessGame<SpacesGame> game)
        where T : ISpace
    {
        return Assert.IsType<T>(game.Game.Space);
    }

    /// <summary>Goes back to the map, and fails when the space does not let the player go.</summary>
    public static void Leave(this HeadlessGame<SpacesGame> game)
    {
        game.Play("press back-to-map\nwait 2 steps");
        Assert.Equal(GameScreen.Map, game.Game.Flow.Screen);
    }

    /// <summary>Plays the same line until something is true.</summary>
    public static void PlayUntil(this HeadlessGame<SpacesGame> game, string script, Func<bool> isTrue, int mostTimes = 600)
    {
        for (int time = 0; time < mostTimes && !isTrue(); time++)
        {
            game.Play(script);
        }

        Assert.True(isTrue(), $"It did not happen while '{script}' was played {mostTimes} times.");
    }

    /// <summary>Holds the keys that lead to a place, until the player is there. Nothing may be in the way.</summary>
    public static void WalkTo(this HeadlessGame<SpacesGame> game, Func<Vector2> findFeet, Vector2 place, float within = 0.15f)
    {
        for (int step = 0; step < 900 && Vector2.Distance(findFeet(), place) > within; step++)
        {
            game.Play($"hold {FindDirection(findFeet(), place)} for 1 step");
        }

        Assert.True(Vector2.Distance(findFeet(), place) <= within, $"The player is at {findFeet()} and did not come to {place}.");
    }

    /// <summary>Gives the key that leads from one place to another, sideways first.</summary>
    public static string FindDirection(Vector2 from, Vector2 to)
    {
        Vector2 way = to - from;
        return MathF.Abs(way.X) > 0.1f
            ? way.X > 0f ? "move-right" : "move-left"
            : way.Y > 0f ? "move-up" : "move-down";
    }

    public static void AssertPlayed(this HeadlessGame<SpacesGame> game, string sound)
    {
        Assert.Contains(game.PlayedSounds, played => played.File == sound);
    }
}
