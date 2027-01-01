// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Cards;

/// <summary>Which cards a deck has. It comes from a file in the game's data, such as <c>cards.json</c>.</summary>
/// <remarks>
/// The format of the file is <c>schemas/cards.schema.json</c>. Use <see cref="CardDeck.Load"/>, which also finds what does not fit together.
/// </remarks>
public sealed record CardsFile
{
    /// <summary>Gets the cards that go through the same numbers in several groups, or null.</summary>
    [DataValue("Cards that go through the same numbers in several groups, such as the four suits of a usual deck. Their names are like red-7.")]
    public IReadOnlyList<CardSeries>? Series { get; init; }

    /// <summary>Gets the cards with names of their own, or null.</summary>
    [DataValue("Cards with names of their own, such as jokers.")]
    public IReadOnlyList<SingleCard>? Singles { get; init; }

    internal static DataFormat<CardsFile> Format { get; } = new(
        "cards", version: 1, "Which cards a deck has. What they do is a matter of the game.", CardsJson.Default.CardsFile);

    /// <summary>Lists every card, in the order of the file. Cards that are there more than once follow each other.</summary>
    internal IEnumerable<CardKind> ListCards()
    {
        foreach (CardSeries series in Series ?? [])
        {
            foreach (string group in series.Groups)
            {
                for (int number = series.LowestNumber; number <= series.HighestNumber; number++)
                {
                    CardKind kind = new(FormattableString.Invariant($"{group}-{number}"), group, number);

                    for (int copy = 0; copy < series.Copies; copy++)
                    {
                        yield return kind;
                    }
                }
            }
        }

        foreach (SingleCard single in Singles ?? [])
        {
            CardKind kind = new(single.Name, single.Group, single.Number);

            for (int copy = 0; copy < single.Copies; copy++)
            {
                yield return kind;
            }
        }
    }

    /// <summary>Finds the mistakes that a schema cannot express, with the names that lead to them in the file.</summary>
    internal IEnumerable<(string Path, string Message)> FindMistakes()
    {
        HashSet<string> names = [];

        for (int index = 0; index < (Series?.Count ?? 0); index++)
        {
            CardSeries series = Series![index];

            if (series.HighestNumber < series.LowestNumber)
            {
                yield return (
                    $"series[{index}].highestNumber",
                    $"'highestNumber' is {series.HighestNumber}, which is below 'lowestNumber' with {series.LowestNumber}. Exchange the two.");
                continue;
            }

            for (int group = 0; group < series.Groups.Count; group++)
            {
                bool isFree = true;

                for (int number = series.LowestNumber; number <= series.HighestNumber; number++)
                {
                    isFree &= names.Add(FormattableString.Invariant($"{series.Groups[group]}-{number}"));
                }

                if (!isFree)
                {
                    yield return (
                        $"series[{index}].groups[{group}]",
                        $"The group '{series.Groups[group]}' has some of these numbers already. Use another name, or raise 'copies' for more of the same cards.");
                }
            }
        }

        for (int index = 0; index < (Singles?.Count ?? 0); index++)
        {
            if (!names.Add(Singles![index].Name))
            {
                yield return (
                    $"singles[{index}].name",
                    $"There is a card with the name '{Singles[index].Name}' already. Use another name, or raise 'copies' for more of the same card.");
            }
        }
    }
}
