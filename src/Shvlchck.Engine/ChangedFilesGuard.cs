// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Platform;

namespace Shvlchck.Engine;

/// <summary>Makes sure that files which a player changed never stop a game, and tells the player what is wrong with them.</summary>
/// <remarks>
/// Most mistakes are found while a file is read, and then the game's own file is used at once. This is for all others, such as two
/// files that do not fit together. The game then begins again without the files that may have caused it.
/// </remarks>
/// <param name="data">The data of the game.</param>
/// <param name="title">The name of the game that the player knows.</param>
/// <param name="showNotice">Shows a title and a text. It returns false when the system cannot do that.</param>
internal sealed class ChangedFilesGuard(GameData data, string title, Func<string, string, bool> showNotice)
{
    private const int MostProblems = 5;

    private int toldCount;

    /// <summary>Runs the game until the player closes it.</summary>
    /// <param name="play">Creates the game and runs it. It can be called several times.</param>
    public void Run(Action play)
    {
        while (true)
        {
            try
            {
                play();
                return;
            }
            catch (Exception exception)
            {
                if (IsAboutTheComputer(exception) || !data.TryPutAsideChanges(exception))
                {
                    throw;
                }

                TellProblems();
            }
        }
    }

    /// <summary>Shows the problems that the player does not know yet. It costs nothing when there are none, so call it in every step.</summary>
    public void TellProblems()
    {
        if (data.ChangeProblemCount == toldCount)
        {
            return;
        }

        IReadOnlyList<string> problems = data.ChangeProblems;
        showNotice(title, Describe([.. problems.Skip(toldCount)]));
        toldCount = problems.Count;
    }

    private string Describe(string[] problems)
    {
        string more = problems.Length > MostProblems ? $"\n\nThere are {problems.Length - MostProblems} more like this." : "";
        return $"Something is wrong with changed files of {title}. It uses its own files instead of these:\n\n"
            + string.Join("\n\n", problems.Take(MostProblems)) + more
            + $"\n\nCorrect them, or delete them to have the original ones again. Then start {title} again.";
    }

    /// <summary>Without a usable graphics card or SDL, the game cannot run with any files.</summary>
    private static bool IsAboutTheComputer(Exception exception)
    {
        return exception is ShvlchckException
        {
            Code: GraphicsErrorCodes.NoSuitableGraphicsCard or PlatformErrorCodes.Sdl3Missing or PlatformErrorCodes.Sdl3WrongVersion
                or PlatformErrorCodes.Sdl3CallFailed,
        };
    }
}
