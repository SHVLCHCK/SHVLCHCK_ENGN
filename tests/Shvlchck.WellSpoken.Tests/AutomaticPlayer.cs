// 261230_code
// 261230_documentation
using Shvlchck.Engine;
using Shvlchck.Games.WellSpoken;
using Shvlchck.Scenes;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Uses the real game as a player would: chooses lines of menus by their text and reads along a way through the story.</summary>
internal static class AutomaticPlayer
{
    private const int MostPresses = 3000;

    /// <summary>Moves to a line of the menu and chooses it.</summary>
    public static void Choose(this HeadlessGame<WellSpokenGame> game, string text)
    {
        for (int press = 0; press < 20 && game.GetSelectedText() != text; press++)
        {
            game.Play("press menu-down");
        }

        Assert.Equal(text, game.GetSelectedText());
        game.Play("press menu-select");
    }

    public static string[] ListMenuLines(this HeadlessGame<WellSpokenGame> game)
    {
        return [.. game.Game.Flow.Menu!.Screen.Items.Select(item => item.Text)];
    }

    public static void GoToTitle(this HeadlessGame<WellSpokenGame> game)
    {
        game.Play("press pause");
        game.Choose("Title screen");
    }

    /// <summary>Reads until the story is over, and takes the answers of one way.</summary>
    /// <param name="game">The game, which reads.</param>
    /// <param name="way">The way, from <see cref="StoryWays"/>.</param>
    /// <param name="afterStep">What to do after every step, or null.</param>
    public static void ReadAlong(this HeadlessGame<WellSpokenGame> game, StoryWay way, Action? afterStep = null)
    {
        Queue<string> answers = new(way.Answers);

        for (int press = 0; press < MostPresses && game.Game.Flow.Screen == GameScreen.Reading; press++)
        {
            SceneReader reader = game.GetReader();

            if (reader.Box.Choices.Count > 0)
            {
                game.Play("wait 20 steps", afterStep);
                string part = reader.Progress.Conversation.Place!.Value.Part;
                string[] expected = answers.Dequeue().Split(": ");
                Assert.Equal(expected[0], part);
                int goal = reader.Box.Choices.Select(choice => choice.GoTo).ToList().IndexOf(expected[1]);

                while (reader.Box.SelectedChoice < goal)
                {
                    game.Play("press choice-down", afterStep);
                }
            }

            game.Play("press go-on", afterStep);
        }

        Assert.Empty(answers);
    }

    private static string GetSelectedText(this HeadlessGame<WellSpokenGame> game)
    {
        return game.Game.Flow.Menu!.Screen.Items[game.Game.Flow.Menu.SelectedIndex].Text;
    }
}
