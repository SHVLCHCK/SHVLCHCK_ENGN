// 270101_code
// 270101_documentation
using System.Collections;

namespace Shvlchck.Walk.Playing;

/// <summary>Does something that takes many steps of a game, a little in each step.</summary>
/// <remarks>
/// What a person does is written as a method with <c>yield return</c>. <c>yield return null</c> lets one step of the game pass.
/// <c>yield return Press(...)</c> does all of that first and then goes on.
/// </remarks>
internal sealed class Doings
{
    private readonly Stack<IEnumerator> running = [];

    public Doings(IEnumerable doing)
    {
        running.Push(doing.GetEnumerator());
    }

    /// <summary>Goes on until a step of the game has to pass.</summary>
    /// <returns>Whether there is more to do after that step.</returns>
    public bool GoOn()
    {
        while (running.TryPeek(out IEnumerator? doing))
        {
            if (!doing.MoveNext())
            {
                running.Pop();
            }
            else if (doing.Current is IEnumerable inner)
            {
                running.Push(inner.GetEnumerator());
            }
            else
            {
                return true;
            }
        }

        return false;
    }
}
