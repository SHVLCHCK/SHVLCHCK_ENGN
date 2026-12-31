// 261230_code
// 261230_documentation
using System.Globalization;
using System.Text;
using System.Text.Json;
using Shvlchck.Battles;
using Shvlchck.Grids;

namespace Shvlchck.BattleViews;

/// <summary>Puts into words what the player can do now, and what it would do.</summary>
/// <param name="texts">The texts.</param>
/// <param name="look">How everybody looks, for their names and for what the conditions do.</param>
/// <param name="lookFile">The file with the texts and the look, for the message when something is missing in it.</param>
public sealed class BattleWords(BattleTexts texts, BattleLook look, string lookFile)
{
    /// <summary>The lower text and what it was written from, so that it is written again only when something changes.</summary>
    private ((Battle? Battle, int Done, int? Fighter, string? Action, GridPlace? Tile) From, string Text) shown;

    /// <summary>Gives a name as the files write it, such as <c>outOfReach</c>.</summary>
    /// <typeparam name="T">The kind of name.</typeparam>
    /// <param name="value">The value.</param>
    public static string ToKey<T>(T value)
        where T : struct, Enum
    {
        return JsonNamingPolicy.CamelCase.ConvertName(value.ToString());
    }

    /// <summary>Writes how the battle stands, or how to choose a level.</summary>
    /// <param name="battle">The battle.</param>
    /// <param name="isChoosingLevel">Whether the player chooses a level now.</param>
    public string WriteTop(Battle battle, bool isChoosingLevel)
    {
        ArgumentNullException.ThrowIfNull(battle);

        if (isChoosingLevel)
        {
            string before = battle.End == BattleEnd.None ? texts.Welcome : Find(texts.Ends, ToKey(battle.End), "ends");
            return $"{before}\n{texts.Choice.Replace("{level}", Find(texts.Levels, ToKey(battle.Level), "levels"), StringComparison.Ordinal)}";
        }

        return Fill(Fill(texts.Top, "round", battle.Round), "last", battle.Aim.LastRound)
            .Replace("{turn}", battle.Turn == BattleSide.Heroes ? texts.OwnTurn : texts.OtherTurn, StringComparison.Ordinal);
    }

    /// <summary>Writes who is chosen, with what, and what a confirmation would do.</summary>
    /// <param name="battle">The battle.</param>
    /// <param name="chooser">What the player chooses.</param>
    /// <param name="doneCount">How many commands were done, so that it notices a change.</param>
    public string WriteChoice(Battle battle, BattleChooser chooser, int doneCount)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(chooser);

        (Battle?, int, int?, string?, GridPlace?) from = (battle, doneCount, chooser.Fighter?.Number, chooser.Action, chooser.Tile);

        if (shown.From != from)
        {
            shown = (from, $"{WriteWho(chooser)}  {WriteWhat(battle, chooser)}\n{texts.Help}");
        }

        return shown.Text;
    }

    private string WriteWho(BattleChooser chooser)
    {
        if (chooser.Fighter is not BattleFighter fighter || chooser.Action is not string action)
        {
            return Find(texts.Foreseen, "nobody", "foreseen");
        }

        string uses = fighter.GetUsesLeft(action) is int count ? Fill(texts.UsesLeft, "count", count) : string.Empty;
        return $"{Find(look.Figures, fighter.Name, "figures").Name}: {Find(texts.Actions, action, "actions")}{uses}.";
    }

    private string WriteWhat(Battle battle, BattleChooser chooser)
    {
        if (chooser.FriendToChoose is BattleFighter friend)
        {
            return Name(battle, Find(texts.Foreseen, "choose", "foreseen"), friend.Number);
        }

        if (chooser.Refusal != BattleRefusal.None)
        {
            return Find(texts.Refusals, ToKey(chooser.Refusal), "refusals");
        }

        if (chooser.Forecast is not BattleForecast forecast)
        {
            return string.Empty;
        }

        BattleCommand last = chooser.Commands[^1];
        return last.Kind switch
        {
            BattleCommandKind.Go => Find(texts.Foreseen, "go", "foreseen"),
            BattleCommandKind.Finish => Find(texts.Foreseen, "finish", "foreseen"),
            _ => WriteEffects(battle, forecast, last.Fighter),
        };
    }

    private string WriteEffects(Battle battle, BattleForecast forecast, int user)
    {
        StringBuilder text = new();

        foreach (BattleEffect effect in forecast.Effects)
        {
            int lost = effect.HealthBefore - effect.HealthAfter;

            if (lost != 0)
            {
                Add(Fill(Find(texts.Foreseen, lost > 0 ? "loses" : "gets", "foreseen"), "count", Math.Abs(lost)), effect.Fighter);
            }

            if (effect.IsOut)
            {
                Add(Find(texts.Foreseen, "out", "foreseen"), effect.Fighter);
                continue;
            }

            if (effect.From != effect.To && effect.Fighter != user)
            {
                Add(Find(texts.Foreseen, "pushed", "foreseen"), effect.Fighter);
            }

            foreach (string condition in effect.NewConditions)
            {
                Add($"{{name}} {Find(look.Conditions, condition, "conditions").Text}.", effect.Fighter);
            }
        }

        return text.Length > 0 ? text.ToString() : Find(texts.Foreseen, "nothing", "foreseen");

        void Add(string pattern, int fighter)
        {
            text.Append(text.Length > 0 ? " " : string.Empty).Append(Name(battle, pattern, fighter));
        }
    }

    private string Name(Battle battle, string pattern, int fighter)
    {
        return pattern.Replace("{name}", Find(look.Figures, battle.Fighters[fighter].Name, "figures").Name, StringComparison.Ordinal);
    }

    private T Find<T>(IReadOnlyDictionary<string, T> entries, string name, string list)
    {
        return BattleViewErrorCodes.Find(entries, name, lookFile, list);
    }

    private static string Fill(string text, string name, int number)
    {
        return text.Replace("{" + name + "}", number.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }
}
