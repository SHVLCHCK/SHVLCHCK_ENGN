// 261228_code
// 261228_documentation
using System.Collections.Immutable;
using Shvlchck.Games.WellSpoken.Files;

namespace Shvlchck.Games.WellSpoken.Telling;

/// <summary>Somebody on the stage, and where they stand.</summary>
internal readonly record struct StagePerson(string Name, StageSpot Spot);

/// <summary>
/// Which place is seen, who is there, which jars are open, who looks at whom, and whose face shows a feeling. It never changes. A direction makes a new one, so an
/// old one can be kept.
/// </summary>
internal sealed class Stage
{
    private static readonly ImmutableSortedDictionary<string, string> NoNames =
        ImmutableSortedDictionary<string, string>.Empty.WithComparers(StringComparer.Ordinal);

    /// <summary>The stage at the start of every scene: no place and nobody there.</summary>
    public static readonly Stage Empty = new(null, [], [], NoNames, NoNames);

    /// <summary>The names of the open jars, in their order.</summary>
    private readonly ImmutableArray<string> openJars;
    private readonly ImmutableSortedDictionary<string, string> looks;
    private readonly ImmutableSortedDictionary<string, string> feelings;

    private Stage(
        string? place,
        ImmutableArray<StagePerson> people,
        ImmutableArray<string> openJars,
        ImmutableSortedDictionary<string, string> looks,
        ImmutableSortedDictionary<string, string> feelings)
    {
        Place = place;
        People = people;
        this.openJars = openJars;
        this.looks = looks;
        this.feelings = feelings;
    }

    /// <summary>The name of the place, or null before the first one.</summary>
    public string? Place { get; }

    /// <summary>Everybody who is there, ordered by name, so that the same stage is always the same whatever way led to it.</summary>
    public ImmutableArray<StagePerson> People { get; }

    public bool Has(string name)
    {
        return TryFind(name, out _);
    }

    public bool TryFind(string name, out StagePerson person)
    {
        foreach (StagePerson other in People)
        {
            if (other.Name == name)
            {
                person = other;
                return true;
            }
        }

        person = default;
        return false;
    }

    /// <summary>Says whether a jar is open. It breaks when it goes away.</summary>
    public bool IsOpen(string jar)
    {
        return openJars.Contains(jar);
    }

    /// <summary>Gets at whom somebody looks because a direction says so, or null.</summary>
    public string? FindLook(string name)
    {
        return looks.GetValueOrDefault(name);
    }

    /// <summary>Gets the feeling that somebody's face shows because a direction says so, or null.</summary>
    public string? FindFeeling(string name)
    {
        return feelings.GetValueOrDefault(name);
    }

    /// <summary>Makes the stage for the next line, before its directions. No direction about looks and feelings counts any more.</summary>
    public Stage BeginLine()
    {
        return looks.IsEmpty && feelings.IsEmpty ? this : new Stage(Place, People, openJars, looks.Clear(), feelings.Clear());
    }

    /// <summary>Makes the stage as it is after a direction. Waiting and sounds change nothing.</summary>
    public Stage After(StageDirection direction, CastFile cast)
    {
        if (direction.ChangePlace is string place)
        {
            return new Stage(place, People, openJars, looks, feelings);
        }

        if (direction.Enter is string enters)
        {
            StagePerson person = new(enters, direction.At ?? cast.People[enters].Stands);
            return new Stage(
                Place, [.. Without(enters).Append(person).OrderBy(other => other.Name, StringComparer.Ordinal)], openJars, looks, feelings);
        }

        if (direction.Leave is string leaves)
        {
            return new Stage(Place, [.. Without(leaves)], openJars.Remove(leaves), looks.Remove(leaves), feelings.Remove(leaves));
        }

        if (direction.Open is string opened)
        {
            ImmutableArray<string> open = [.. openJars.Remove(opened).Append(opened).Order(StringComparer.Ordinal)];
            return new Stage(Place, People, open, looks, feelings);
        }

        if (direction.Seal is string closed)
        {
            return new Stage(Place, People, openJars.Remove(closed), looks, feelings);
        }

        return direction switch
        {
            { Who: string who, LookAt: string goal } => new Stage(Place, People, openJars, looks.SetItem(who, goal), feelings),
            { Who: string who, Feels: string feeling } => new Stage(Place, People, openJars, looks, feelings.SetItem(who, feeling)),
            _ => this,
        };
    }

    /// <summary>Makes the stage as it is when the words of a line begin.</summary>
    public Stage After(SceneLine line, CastFile cast)
    {
        return (line.Before ?? []).Aggregate(BeginLine(), (stage, direction) => stage.After(direction, cast));
    }

    /// <summary>Describes the place and the people in a text that is the same for the same stage.</summary>
    public string Describe()
    {
        return $"{Place}: {string.Join(", ", People.Select(person => $"{person.Name} {person.Spot}{(IsOpen(person.Name) ? " open" : string.Empty)}"))}";
    }

    private IEnumerable<StagePerson> Without(string name)
    {
        return People.Where(person => person.Name != name);
    }
}
