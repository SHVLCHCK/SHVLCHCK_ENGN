// 261231_code
// 261231_documentation
using System.Globalization;
using Shvlchck.Fights;
using Shvlchck.Games.ActionRoguelite.Carrying;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Upgrades;
using Shvlchck.InventoryViews;
using Shvlchck.Numbers;

namespace Shvlchck.Games.ActionRoguelite.Bag;

/// <summary>Works out what a thing would change, compared with what she wears. All numbers count her upgrades too.</summary>
/// <param name="look">The words.</param>
internal sealed class BagHints(BagLookFile look)
{
    /// <summary>One number of a tool or a jar.</summary>
    private readonly record struct HandNumber(string Word, float Value, string Unit, bool IsLessBetter = false);

    /// <summary>Tells about a thing.</summary>
    /// <param name="run">The night.</param>
    /// <param name="thing">Its name in items.json.</param>
    /// <param name="count">How many there are.</param>
    /// <param name="isWorn">Whether it is the one that she wears.</param>
    public InventoryHint Tell(IBagHolder run, string thing, int count, bool isWorn)
    {
        CarryingRules rules = run.Belongings.Rules;
        ItemEntry item = rules.Items[thing];
        string? other = isWorn ? null : run.Belongings.FindWornInstead(thing);
        return new InventoryHint(
            CarryingWords.Name(rules, thing, count),
            rules.Finds.Things[thing].About,
            !rules.Wearables.Contains(thing) ? null
                : isWorn ? look.Texts.IsWorn
                : other is null ? look.Texts.InsteadOfNothing
                : look.Texts.InsteadOf.Replace("{thing}", rules.Finds.Things[other].Name, StringComparison.Ordinal),
            item.Tool is not null || item.Jar is not null ? TellOfHand(run, item, other is null ? null : rules.Items[other])
                : thing == CarryingRules.Cake ? [new InventoryHintLine(FillCake(run), 0)]
                : TellOfNumbers(run, thing, isWorn));
    }

    private string FillCake(IBagHolder run)
    {
        return look.Texts.Cake.Replace("{hearts}", Write(run.Files.Extras.CakeHearts), StringComparison.Ordinal);
    }

    /// <summary>What she wears is compared with nothing in its place, and everything else with what is there.</summary>
    private static List<InventoryHintLine> TellOfNumbers(IBagHolder run, string thing, bool isWorn)
    {
        if (!run.Belongings.Rules.Wearables.Contains(thing))
        {
            return [];
        }

        UpgradesFile upgrades = run.Files.Upgrades;
        UpgradeWords words = new(upgrades, run.BaseHearts);
        IReadOnlyDictionary<string, NumberResult> before = isWorn ? run.CountNumbersWithout(thing) : run.CountNumbers();
        IReadOnlyDictionary<string, NumberResult> after = isWorn ? run.CountNumbers() : run.CountNumbers(thing);
        List<InventoryHintLine> lines = [];

        foreach ((string name, ShownNumber number) in upgrades.Numbers)
        {
            (float from, float to) = (before[name].Value, after[name].Value);

            if (from != to)
            {
                int sign = to > from == (number.LessIsBetter != true) ? 1 : -1;
                lines.Add(new InventoryHintLine($"{WriteSign(sign)}{number.LongWord ?? number.Word} {words.WriteNumber(name, from)} to {words.WriteNumber(name, to)}", sign));
            }
        }

        return lines;
    }

    private List<InventoryHintLine> TellOfHand(IBagHolder run, ItemEntry item, ItemEntry? other)
    {
        FightFiles files = run.Files;
        List<HandNumber> others = other is null ? [] : ListNumbers(files, other);
        List<InventoryHintLine> lines = [];

        foreach (HandNumber number in ListNumbers(files, item))
        {
            HandNumber? there = others.Where(candidate => candidate.Word == number.Word).Cast<HandNumber?>().FirstOrDefault();
            int sign = there is HandNumber compared && Write(compared.Value) != Write(number.Value)
                ? number.Value > compared.Value == !number.IsLessBetter ? 1 : -1
                : 0;
            string from = sign == 0 ? "" : $"{Write(there!.Value.Value)} to ";
            lines.Add(new InventoryHintLine($"{WriteSign(sign)}{number.Word} {from}{Write(number.Value)}{number.Unit}", sign));
        }

        return lines;
    }

    /// <summary>Reads out of the moves what a tool or a jar does, so that a hint is never different from the fight.</summary>
    private List<HandNumber> ListNumbers(FightFiles files, ItemEntry item)
    {
        BagTexts texts = look.Texts;
        List<HandNumber> numbers = [];
        bool isTool = item.Tool is not null;
        string move = isTool
            ? files.Heroine.Tools.First(tool => tool.Name == item.Tool).Swing
            : files.Heroine.Jars.First(jar => jar.Name == item.Jar).Move;
        IReadOnlyList<MovePart> parts = files.Moves.GetMove(move);
        StrikePart[] strikes = [.. parts.OfType<StrikePart>()];

        if (strikes.Length > 0)
        {
            numbers.Add(new HandNumber(texts.Damage, strikes.Max(strike => strike.Damage), ""));

            if (isTool)
            {
                numbers.Add(new HandNumber(texts.Hits, strikes.Length, ""));
            }

            (float reach, float? degrees) = strikes[0].Area switch
            {
                SliceArea slice => (slice.Tiles, slice.Degrees),
                CircleArea circle => (circle.Tiles, (float?)null),
                _ => (0f, null),
            };
            numbers.Add(new HandNumber(texts.Reach, reach, " tiles"));

            if (degrees is float width)
            {
                numbers.Add(new HandNumber(texts.Width, width, " degrees"));
            }
        }

        foreach (ShootPart shoot in parts.OfType<ShootPart>())
        {
            ShotSettings shot = files.Moves.Shots![shoot.Shot];
            numbers.Add(new HandNumber(texts.Count, shoot.Count ?? 1, ""));

            if (shot.Damage > 0)
            {
                numbers.Add(new HandNumber(texts.Damage, shot.Damage, ""));
            }

            if (shot.Leaves is string cloud)
            {
                numbers.Add(new HandNumber(texts.Reach, files.Moves.Clouds![cloud].Tiles, " tiles"));
                numbers.Add(new HandNumber(texts.Stays, files.Moves.Clouds[cloud].Seconds, " s"));
            }
        }

        if (isTool)
        {
            numbers.Add(new HandNumber(texts.Time, parts.Sum(part => part.Seconds), " s", IsLessBetter: true));
        }

        return numbers;
    }

    private static string WriteSign(int sign)
    {
        return sign > 0 ? "+ " : sign < 0 ? "- " : "";
    }

    private static string Write(float value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
