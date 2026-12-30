// 261229_code
// 261229_documentation
using Shvlchck.Core.Data;

namespace Shvlchck.Core.Input;

/// <summary>Explains that the code of a game uses an action that <c>input.json</c> does not have.</summary>
internal static class UnknownAction
{
    public static ShvlchckException CreateError(string action, IReadOnlyList<string> actionNames)
    {
        string advice = CloseName.Find(action, actionNames) is string closeName
            ? $"Did you mean '{closeName}'?"
            : $"Add it to {InputFile.FileName} in the game's data folder, or correct the name in the code. {Describe(actionNames)}";
        return new ShvlchckException(InputErrorCodes.UnknownAction, $"There is no action named '{action}'. {advice}");
    }

    private static string Describe(IReadOnlyList<string> actionNames)
    {
        return actionNames.Count == 0
            ? "The game has no actions yet."
            : $"The game's actions are: {string.Join(", ", actionNames)}.";
    }
}
