// 261231_code
// 261231_documentation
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

    /// <summary>The names of all spaces and subspaces that somebody has built.</summary>
    public static IEnumerable<string> BuiltNames =>
        SpaceList.Everything.Where(space => space.Create is not null).Select(space => space.Name);

    /// <param name="name">The space to begin in, or null for the map.</param>
    /// <param name="playerFiles">Where the settings are, or null for none.</param>
    public static HeadlessGame<SpacesGame> Start(string? name = null, PlayerFiles? playerFiles = null)
    {
        SpaceEntry? space = name is null ? null : SpaceList.Find(name) ?? throw new ArgumentException($"There is no space '{name}'.");
        return HeadlessGame.Start(start => new SpacesGame(start, space), playerFiles: playerFiles);
    }

    /// <summary>Gives the space where the player is.</summary>
    public static T Get<T>(this HeadlessGame<SpacesGame> game)
        where T : ISpace
    {
        return Assert.IsType<T>(game.Game.Space);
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
}
