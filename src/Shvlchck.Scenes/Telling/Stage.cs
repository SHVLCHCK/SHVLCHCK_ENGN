// 261228_code
// 261228_documentation
using System.Collections.Immutable;

namespace Shvlchck.Scenes;

/// <summary>Somebody on the stage, and where they stand.</summary>
/// <param name="Name">Who it is, by the name in the cast.</param>
/// <param name="Spot">Where they stand, or null in a game that never says it.</param>
public readonly record struct StagePerson(string Name, StageSpot? Spot);

/// <summary>
/// Which place is seen, who is there, who looks at whom, and whose face shows a feeling. It never changes. A direction makes a new one, so an
/// old one can be kept.
/// </summary>
public sealed class Stage
{
    private static readonly ImmutableSortedDictionary<string, string> NoNames =
        ImmutableSortedDictionary<string, string>.Empty.WithComparers(StringComparer.Ordinal);

    /// <summary>The marks of the game, ordered by the person and then by the mark.</summary>
    private readonly ImmutableArray<StageMark> marks;
    private readonly ImmutableSortedDictionary<string, string> looks;
    private readonly ImmutableSortedDictionary<string, string> feelings;

    private Stage(
        string? place,
        ImmutableArray<StagePerson> people,
        ImmutableArray<StageMark> marks,
        ImmutableSortedDictionary<string, string> looks,
        ImmutableSortedDictionary<string, string> feelings)
    {
        Place = place;
        People = people;
        this.marks = marks;
        this.looks = looks;
        this.feelings = feelings;
    }

    /// <summary>Gets the stage at the start of every scene: no place and nobody there.</summary>
    public static Stage Empty { get; } = new(null, [], [], NoNames, NoNames);

    /// <summary>Gets the name of the place, or null before the first one.</summary>
    public string? Place { get; }

    /// <summary>Gets everybody who is there, ordered by name, so that the same stage is always the same whatever way led to it.</summary>
    public ImmutableArray<StagePerson> People { get; }

    /// <summary>Says whether somebody is there.</summary>
    /// <param name="name">The name in the cast.</param>
    /// <returns>True when they are there.</returns>
    public bool Has(string name)
    {
        return TryFind(name, out _);
    }

    /// <summary>Finds somebody who is there.</summary>
    /// <param name="name">The name in the cast.</param>
    /// <param name="person">The person, when this returns true.</param>
    /// <returns>True when they are there.</returns>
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

    /// <summary>Gets at whom somebody looks because a direction says so.</summary>
    /// <param name="name">The name in the cast.</param>
    /// <returns>The name of the other one, or null.</returns>
    public string? FindLook(string name)
    {
        return looks.GetValueOrDefault(name);
    }

    /// <summary>Gets the feeling that somebody's face shows because a direction says so.</summary>
    /// <param name="name">The name in the cast.</param>
    /// <returns>The name of the feeling, or null.</returns>
    public string? FindFeeling(string name)
    {
        return feelings.GetValueOrDefault(name);
    }

    /// <summary>Says whether somebody has a mark of the game.</summary>
    /// <param name="name">The name in the cast.</param>
    /// <param name="mark">The mark, from <see cref="Mark"/>.</param>
    /// <returns>True when they have it.</returns>
    public bool HasMark(string name, string mark)
    {
        foreach (StageMark other in marks)
        {
            if (other.Name == name && other.Mark == mark)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gives somebody a mark for something that only this game knows, such as "open" for a jar or "asleep" for a dog. They have it until
    /// <see cref="Unmark"/>, until they go away, or until the scene ends. Use it in <see cref="StageDirection.Change"/>.
    /// </summary>
    /// <param name="name">The name in the cast.</param>
    /// <param name="mark">A word of your own.</param>
    /// <returns>The new stage.</returns>
    public Stage Mark(string name, string mark)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(mark);
        IEnumerable<StageMark> all = marks.Append(new StageMark(name, mark));
        return HasMark(name, mark)
            ? this
            : new Stage(
                Place, People, [.. all.OrderBy(other => other.Name, StringComparer.Ordinal).ThenBy(other => other.Mark, StringComparer.Ordinal)], looks, feelings);
    }

    /// <summary>Takes a mark away. Without it, nothing changes.</summary>
    /// <param name="name">The name in the cast.</param>
    /// <param name="mark">The mark.</param>
    /// <returns>The new stage.</returns>
    public Stage Unmark(string name, string mark)
    {
        return new Stage(Place, People, marks.Remove(new StageMark(name, mark)), looks, feelings);
    }

    /// <summary>
    /// Makes the stage as it is after a direction. Waiting and sounds change nothing. A game that shows somebody outside of a story, such as in
    /// a menu, can use it too.
    /// </summary>
    /// <param name="direction">What happens.</param>
    /// <param name="cast">Everybody who can be there, for where they usually stand.</param>
    /// <returns>The new stage.</returns>
    public Stage After(StageDirection direction, IReadOnlyDictionary<string, SceneCastMember> cast)
    {
        ArgumentNullException.ThrowIfNull(direction);
        ArgumentNullException.ThrowIfNull(cast);
        Stage stage = direction switch
        {
            { ChangePlace: string place } => new Stage(place, People, marks, looks, feelings),
            { Enter: string enters } => Add(new StagePerson(enters, direction.At ?? cast.GetValueOrDefault(enters)?.Stands)),
            { Leave: string leaves } => Remove(leaves),
            { Who: string who, LookAt: string goal } => new Stage(Place, People, marks, looks.SetItem(who, goal), feelings),
            { Who: string who, Feels: string feeling } => new Stage(Place, People, marks, looks, feelings.SetItem(who, feeling)),
            _ => this,
        };
        return direction.Change(stage);
    }

    /// <summary>
    /// Describes the place, the people and their marks in a text that is the same for the same stage. It is for tests and for people who look
    /// for a mistake, and not for players.
    /// </summary>
    /// <returns>A text such as <c>well: heroine Left, well digger Right open</c>.</returns>
    public string Describe()
    {
        return $"{Place}: {string.Join(", ", People.Select(Describe))}";
    }

    /// <summary>Makes the stage for the next line, before its directions. No direction about looks and feelings counts any more.</summary>
    internal Stage BeginLine()
    {
        return looks.IsEmpty && feelings.IsEmpty ? this : new Stage(Place, People, marks, looks.Clear(), feelings.Clear());
    }

    /// <summary>Makes the stage as it is when the words of a line begin.</summary>
    internal Stage After(StoryLine line, IReadOnlyDictionary<string, SceneCastMember> cast)
    {
        return line.Directions.Aggregate(BeginLine(), (stage, direction) => stage.After(direction, cast));
    }

    private string Describe(StagePerson person)
    {
        IEnumerable<string> own = marks.Where(mark => mark.Name == person.Name).Select(mark => mark.Mark);
        return string.Join(' ', [person.Name, .. person.Spot is StageSpot spot ? [spot.ToString()] : Array.Empty<string>(), .. own]);
    }

    private Stage Add(StagePerson person)
    {
        IEnumerable<StagePerson> all = Without(person.Name).Append(person).OrderBy(other => other.Name, StringComparer.Ordinal);
        return new Stage(Place, [.. all], marks, looks, feelings);
    }

    private Stage Remove(string name)
    {
        return new Stage(Place, [.. Without(name)], marks.RemoveAll(mark => mark.Name == name), looks.Remove(name), feelings.Remove(name));
    }

    private IEnumerable<StagePerson> Without(string name)
    {
        return People.Where(person => person.Name != name);
    }

    private readonly record struct StageMark(string Name, string Mark);
}
