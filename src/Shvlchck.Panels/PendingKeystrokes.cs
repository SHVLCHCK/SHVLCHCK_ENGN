// 261228_code
// 261228_documentation
using Shvlchck.Core;

namespace Shvlchck.Panels;

/// <summary>Hands out what was typed in small portions, so that nothing goes to the wrong control.</summary>
/// <remarks>
/// Tab goes to the next control only at the end of a step. Whoever types quickly, or a script, can already have the next letters in the
/// same step, and they are for that next control. So a step gets everything up to the first keystroke that may lead somewhere else, and
/// the rest waits for the next step.
/// </remarks>
internal sealed class PendingKeystrokes
{
    /// <summary>More than anybody can type before the program is ready again. It keeps a stuck key from filling the memory.</summary>
    private const int MostWaiting = 1000;

    private readonly Queue<Keystroke> waiting = new();
    private readonly List<Keystroke> now = [];

    /// <summary>What this step has and no control took yet.</summary>
    public IReadOnlyList<Keystroke> Now => now;

    public void Begin(IReadOnlyList<Keystroke> typed, bool isInField)
    {
        now.Clear();

        for (int index = 0; index < typed.Count && waiting.Count < MostWaiting; index++)
        {
            waiting.Enqueue(typed[index]);
        }

        while (waiting.TryDequeue(out Keystroke keystroke))
        {
            now.Add(keystroke);

            if (!isInField || LeadsAway(keystroke))
            {
                break;
            }
        }
    }

    public void RemoveAt(int index)
    {
        now.RemoveAt(index);
    }

    /// <summary>Takes a key, if it was pressed.</summary>
    public bool Take(EditingKey key, out Keystroke taken)
    {
        for (int index = 0; index < now.Count; index++)
        {
            if (now[index].Is(key))
            {
                taken = now[index];
                now.RemoveAt(index);
                return true;
            }
        }

        taken = default;
        return false;
    }

    /// <summary>Takes a key only when it was pressed anew, and not when it is still held.</summary>
    public bool TakePress(EditingKey key)
    {
        return Take(key, out Keystroke taken) && !taken.IsRepeat;
    }

    public bool TakeShortcut(char letter, bool hasShift)
    {
        for (int index = 0; index < now.Count; index++)
        {
            if (now[index].IsShortcut(letter, hasShift))
            {
                now.RemoveAt(index);
                return true;
            }
        }

        return false;
    }

    private static bool LeadsAway(in Keystroke keystroke)
    {
        return keystroke.Kind == KeystrokeKind.Shortcut
            || (keystroke.Kind == KeystrokeKind.Key && keystroke.Key
                is EditingKey.Tab or EditingKey.Enter or EditingKey.Escape or EditingKey.Up or EditingKey.Down);
    }
}
