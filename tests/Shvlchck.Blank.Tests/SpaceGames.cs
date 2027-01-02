// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Blank;
using Shvlchck.Games.Blank.Shared;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Blank.Tests;

/// <summary>Starts the real game with its real data and without a window.</summary>
internal static class SpaceGames
{
    /// <summary>The folder with the code and the data.</summary>
    public static readonly string Source = Path.Combine(SavedSchema.FindRepository(), "games/Blank/src");

    /// <summary>The action that takes the player out of a place, for a script.</summary>
    public const string LeaveActions = "pause";

    /// <summary>The names of all places that the player can choose.</summary>
    public static IEnumerable<string> BuiltNames =>
        SpaceList.Everything.Where(space => space.Create is not null).Select(space => space.Name);

    /// <param name="name">The place to begin in, or null for the title screen.</param>
    /// <param name="playerFiles">Where the settings are, or null for none.</param>
    /// <param name="canTakeScreenshots">Whether it can draw. Such a test belongs to the collection of <see cref="SavedPicture"/>.</param>
    public static HeadlessGame<BlankGame> Start(string? name = null, PlayerFiles? playerFiles = null, bool canTakeScreenshots = false)
    {
        SpaceEntry? space = name is null ? null : SpaceList.Find(name) ?? throw new ArgumentException($"There is no place '{name}'.");

        return HeadlessGame.Start(start => new BlankGame(start, space), playerFiles: playerFiles, canTakeScreenshots: canTakeScreenshots);
    }

    /// <summary>Gives the place where the player is.</summary>
    public static T Get<T>(this HeadlessGame<BlankGame> game)
        where T : ISpace
    {
        return Assert.IsType<T>(game.Game.Space);
    }

    /// <summary>Goes back to the title screen, and fails when the place does not let the player go.</summary>
    public static void Leave(this HeadlessGame<BlankGame> game)
    {
        game.Play("press pause\nwait 1 step");
        Assert.Equal(GameScreen.Paused, game.Game.Flow.Screen);
        game.Choose(MenuAction.Title);
        Assert.Equal(GameScreen.Title, game.Game.Flow.Screen);
    }

    /// <summary>Goes to a line of the menu that is open, and presses it.</summary>
    public static void Choose(this HeadlessGame<BlankGame> game, MenuAction action)
    {
        game.Select(action);
        game.Play("press menu-select\nwait 1 step");
    }

    /// <summary>Goes to a line of the menu that is open.</summary>
    public static void Select(this HeadlessGame<BlankGame> game, MenuAction action)
    {
        for (int line = 0; line < 30 && game.Game.Flow.Menu!.SelectedItem.Action != action; line++)
        {
            game.Play("press menu-down");
        }

        Assert.Equal(action, game.Game.Flow.Menu!.SelectedItem.Action);
    }

    /// <summary>Plays the same line until something is true.</summary>
    public static void PlayUntil(this HeadlessGame<BlankGame> game, string script, Func<bool> isTrue, int mostTimes = 600)
    {
        for (int time = 0; time < mostTimes && !isTrue(); time++)
        {
            game.Play(script);
        }

        Assert.True(isTrue(), $"It did not happen while '{script}' was played {mostTimes} times.");
    }

    /// <summary>Holds the keys that lead to a place, until the player is there. Nothing may be in the way.</summary>
    public static void WalkTo(this HeadlessGame<BlankGame> game, Func<Vector2> findFeet, Vector2 place, float within = 0.15f)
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

    public static void AssertPlayed(this HeadlessGame<BlankGame> game, string sound)
    {
        Assert.Contains(game.PlayedSounds, played => played.File == sound);
    }

    /// <summary>Fails when a picture has the same color everywhere.</summary>
    public static void AssertShowsSomething(Image picture)
    {
        Color corner = picture.GetPixel(0, 0);
        IEnumerable<Color> everyEighthPixel =
            from y in Enumerable.Range(0, picture.Height / 8)
            from x in Enumerable.Range(0, picture.Width / 8)
            select picture.GetPixel(x * 8, y * 8);
        Assert.Contains(everyEighthPixel, color => color != corner);
    }
}
