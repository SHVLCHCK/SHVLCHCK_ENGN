// 270101_code
// 270101_documentation
using System.Collections;
using System.Reflection;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Walk.Playing;

namespace Shvlchck.Walk.Walks;

/// <summary>How a person walks through one game.</summary>
internal abstract class GameWalk
{
    /// <summary>The name of the game.</summary>
    public abstract string Name { get; }

    /// <summary>Everywhere the walk goes, in this order.</summary>
    public abstract IReadOnlyList<Stop> Stops { get; }

    /// <summary>The program of the game, which knows where its data is.</summary>
    public abstract Assembly GameAssembly { get; }

    /// <summary>Makes the game. It happens once for each window.</summary>
    public abstract Game CreateGame(GameStart start);

    /// <summary>Goes to a stop from the first screen, tries everything there, takes the picture and goes back to the first screen.</summary>
    /// <param name="visit">Where the person writes down what happens.</param>
    /// <param name="person">The person.</param>
    public abstract IEnumerable Visit(Visit visit, Person person);

    /// <summary>Finds the way back to the first screen from wherever the person got lost.</summary>
    public abstract IEnumerable GoHome(Person person);
}
