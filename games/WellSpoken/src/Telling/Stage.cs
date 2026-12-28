// 261227_code
// 261227_documentation
using System.Collections.Immutable;
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.Games.WellSpoken.Telling;

/// <summary>Somebody on the stage, and where they stand.</summary>
internal readonly record struct StagePerson(string Name, StageSpot Spot);

/// <summary>
/// Which place is seen, who is there, and who looks at whom. It never changes. A direction makes a new one, so an old one can be kept.
/// </summary>
internal sealed class Stage
{
    /// <summary>The stage at the start of every scene: no place and nobody there.</summary>
    public static readonly Stage Empty = new(null, [], ImmutableSortedDictionary<string, string>.Empty.WithComparers(StringComparer.Ordinal));

    private readonly ImmutableSortedDictionary<string, string> looks;

    private Stage(string? place, ImmutableArray<StagePerson> people, ImmutableSortedDictionary<string, string> looks)
    {
        Place = place;
        People = people;
        this.looks = looks;
    }

    /// <summary>The name of the place, or null before the first one.</summary>
    public string? Place { get; }

    /// <summary>Everybody who is there, ordered by name, so that the same stage is always the same whatever way led to it.</summary>
    public ImmutableArray<StagePerson> People { get; }

    public bool Has(string name)
    {
        return People.Any(person => person.Name == name);
    }

    /// <summary>Gets at whom somebody looks because a direction says so, or null.</summary>
    public string? FindLook(string name)
    {
        return looks.GetValueOrDefault(name);
    }

    /// <summary>Makes the stage for the next line, before its directions. Nobody looks at anybody in particular any more.</summary>
    public Stage BeginLine()
    {
        return looks.IsEmpty ? this : new Stage(Place, People, looks.Clear());
    }

    /// <summary>Makes the stage as it is after a direction. Waiting and sounds change nothing.</summary>
    public Stage After(StageDirection direction, CastFile cast)
    {
        if (direction.ChangePlace is string place)
        {
            return new Stage(place, People, looks);
        }

        if (direction.Enter is string enters)
        {
            StagePerson person = new(enters, direction.At ?? cast.People[enters].Stands);
            return new Stage(Place, [.. Without(enters).Append(person).OrderBy(other => other.Name, StringComparer.Ordinal)], looks);
        }

        if (direction.Leave is string leaves)
        {
            return new Stage(Place, [.. Without(leaves)], looks.Remove(leaves));
        }

        return direction is { Who: string who, LookAt: string goal } ? new Stage(Place, People, looks.SetItem(who, goal)) : this;
    }

    /// <summary>Makes the stage as it is when the words of a line begin.</summary>
    public Stage After(SceneLine line, CastFile cast)
    {
        return (line.Before ?? []).Aggregate(BeginLine(), (stage, direction) => stage.After(direction, cast));
    }

    /// <summary>Describes the place and the people in a text that is the same for the same stage.</summary>
    public string Describe()
    {
        return $"{Place}: {string.Join(", ", People.Select(person => $"{person.Name} {person.Spot}"))}";
    }

    private IEnumerable<StagePerson> Without(string name)
    {
        return People.Where(person => person.Name != name);
    }
}
