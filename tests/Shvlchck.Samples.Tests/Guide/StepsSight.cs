// 270101_code
// 270101_documentation
using Shvlchck.Grids;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Somebody on the map. Only their own side may know how many coins they carry.</summary>
internal sealed record StepsPerson(int Side, GridPlace Place, int Coins);

/// <summary>What one side may know about somebody.</summary>
internal readonly record struct StepsPiece(int? Coins);

/// <summary>Everything that is true. Only <see cref="SideView{TTile, TPiece}"/> may ask it.</summary>
internal readonly struct StepsWorld(StepsMap map, IReadOnlyList<StepsPerson> people, int sight) : ISightWorld<char, StepsPiece>
{
    public int PieceCount => people.Count;

    public bool Contains(GridPlace tile)
    {
        return map.Contains(tile);
    }

    public bool Hides(GridPlace tile)
    {
        return map[tile] == '#';
    }

    public char GetTile(GridPlace tile)
    {
        return map[tile];
    }

    public SightPiece GetPiece(int piece)
    {
        return new SightPiece(people[piece].Side, new GridArea(people[piece].Place, 1), sight);
    }

    public StepsPiece Describe(int piece, int side)
    {
        return new StepsPiece(people[piece].Side == side ? people[piece].Coins : null);
    }
}

/// <summary>A game in which each of two sides knows only what it has seen.</summary>
internal sealed class StepsSight
{
    private readonly StepsMap map;
    private readonly int sight;

    public StepsSight(StepsMap map, IEnumerable<StepsPerson> people, int sight)
    {
        this.map = map;
        this.sight = sight;
        People = [.. people];
        Views = [new(side: 0, map.Columns, map.Rows), new(side: 1, map.Columns, map.Rows)];
        LookAround();
    }

    public List<StepsPerson> People { get; }

    public SideView<char, StepsPiece>[] Views { get; }

    public void Move(int person, GridPlace tile)
    {
        People[person] = People[person] with { Place = tile };
        LookAround();
    }

    private void LookAround()
    {
        foreach (SideView<char, StepsPiece> view in Views)
        {
            view.Look(new StepsWorld(map, People, sight));
        }
    }
}
