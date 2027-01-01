// 270101_code
// 270101_documentation
using Shvlchck.Panels;

namespace Shvlchck.Editors.IMGEDTR;

/// <summary>The buttons and the keys for taking back what was done, which are the same on every page.</summary>
internal static class HistoryButtons
{
    /// <summary>Shows both buttons beside each other, and does what they or the keys say.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="history">What was done.</param>
    /// <param name="canUseKeys">Whether the keys count now.</param>
    public static void Show<T>(ToolScreen screen, ChangeHistory<T> history, bool canUseKeys = true)
        where T : class
    {
        screen.BeginDisabled(!history.CanUndo);
        bool isUndo = screen.Button("Undo");
        screen.Hint(history.UndoName is string undone ? $"Takes the last change back: {undone}." : "Nothing was changed yet.");
        screen.EndDisabled();
        screen.SameLine();
        screen.BeginDisabled(!history.CanRedo);
        bool isRedo = screen.Button("Redo");
        screen.Hint(history.RedoName is string redone ? $"Does this again: {redone}." : "Nothing was taken back.");
        screen.EndDisabled();

        if (isUndo || (canUseKeys && screen.WasShortcutPressed('z')))
        {
            history.Undo();
        }

        if (isRedo || (canUseKeys && (screen.WasShortcutPressed('y') || screen.WasShortcutPressed('z', hasShift: true))))
        {
            history.Redo();
        }
    }
}
