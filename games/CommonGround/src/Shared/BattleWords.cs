// 261230_code
// 261230_documentation
using System.Globalization;
using System.Text;
using System.Text.Json;
using Shvlchck.Battles;
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>How a condition shows.</summary>
internal sealed record BattleConditionLook
{
    [DataValue("The color of its square above the head.")]
    public required Color Color { get; init; }

    [DataValue("What it does, after a name, such as 'is slowed down'.")]
    public required string Text { get; init; }
}

/// <summary>The texts of a battle. Actions of the player in braces, such as <c>{choose}</c>, become their keys.</summary>
internal sealed record BattleTexts
{
    [DataValue("Before the first battle.")]
    public required string Welcome { get; init; }

    [DataValue("After a battle, by how it ended.")]
    public required IReadOnlyDictionary<string, string> Ends { get; init; }

    [DataValue("How to choose a level. {level} is its name.")]
    public required string Choice { get; init; }

    [DataValue("The names of the levels.")]
    public required IReadOnlyDictionary<string, string> Levels { get; init; }

    [DataValue("The line at the top. {round} and {last} are numbers, and {turn} is one of the next two.")]
    public required string Top { get; init; }

    [DataValue("When it is the player's turn.")]
    public required string OwnTurn { get; init; }

    [DataValue("When it is the turn of the others.")]
    public required string OtherTurn { get; init; }

    [DataValue("The keys, below everything.")]
    public required string Help { get; init; }

    [DataValue("The names of the actions.")]
    public required IReadOnlyDictionary<string, string> Actions { get; init; }

    [DataValue("After the name of an action that can be used only a few times. {count} is how often.")]
    public required string UsesLeft { get; init; }

    [DataValue(
        "What a confirmation would do: 'go', 'finish', 'choose', 'nobody' when nobody is chosen, and for each effect 'loses', 'gets', 'out', "
            + "'pushed' and 'nothing'. {name} is who, and {count} how much.")]
    public required IReadOnlyDictionary<string, string> Foreseen { get; init; }

    [DataValue("Why something cannot be done, by the name of the reason, such as 'outOfReach'.")]
    public required IReadOnlyDictionary<string, string> Refusals { get; init; }
}

/// <summary>Puts into words what the player can do now, and what it would do.</summary>
/// <param name="texts">The texts.</param>
/// <param name="figures">Everybody who fights, for their names.</param>
/// <param name="conditions">What the conditions do.</param>
internal sealed class BattleWords(
    BattleTexts texts, IReadOnlyDictionary<string, BattleFigure> figures, IReadOnlyDictionary<string, BattleConditionLook> conditions)
{
    /// <summary>The lower text and what it was written from, so that it is written again only when something changes.</summary>
    private ((Battle? Battle, int Done, int? Fighter, string? Action, GridPlace? Tile) From, string Text) shown;

    /// <summary>Gives a name as the files write it, such as <c>outOfReach</c>.</summary>
    public static string ToKey<T>(T value)
        where T : struct, Enum
    {
        return JsonNamingPolicy.CamelCase.ConvertName(value.ToString());
    }

    /// <summary>Writes how the battle stands, or how to choose a level.</summary>
    public string WriteTop(Battle battle, bool isChoosingLevel)
    {
        if (isChoosingLevel)
        {
            string before = battle.End == BattleEnd.None ? texts.Welcome : texts.Ends[ToKey(battle.End)];
            return $"{before}\n{texts.Choice.Replace("{level}", texts.Levels[ToKey(battle.Level)], StringComparison.Ordinal)}";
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
            return texts.Foreseen["nobody"];
        }

        string uses = fighter.GetUsesLeft(action) is int count ? Fill(texts.UsesLeft, "count", count) : string.Empty;
        return $"{figures[fighter.Name].Name}: {texts.Actions[action]}{uses}.";
    }

    private string WriteWhat(Battle battle, BattleChooser chooser)
    {
        if (chooser.FriendToChoose is BattleFighter friend)
        {
            return Name(battle, texts.Foreseen["choose"], friend.Number);
        }

        if (chooser.Refusal != BattleRefusal.None)
        {
            return texts.Refusals[ToKey(chooser.Refusal)];
        }

        if (chooser.Forecast is not BattleForecast forecast)
        {
            return string.Empty;
        }

        BattleCommand last = chooser.Commands[^1];
        return last.Kind switch
        {
            BattleCommandKind.Go => texts.Foreseen["go"],
            BattleCommandKind.Finish => texts.Foreseen["finish"],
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
                Add(Fill(texts.Foreseen[lost > 0 ? "loses" : "gets"], "count", Math.Abs(lost)), effect.Fighter);
            }

            if (effect.IsOut)
            {
                Add(texts.Foreseen["out"], effect.Fighter);
                continue;
            }

            if (effect.From != effect.To && effect.Fighter != user)
            {
                Add(texts.Foreseen["pushed"], effect.Fighter);
            }

            foreach (string condition in effect.NewConditions)
            {
                Add($"{{name}} {conditions[condition].Text}.", effect.Fighter);
            }
        }

        return text.Length > 0 ? text.ToString() : texts.Foreseen["nothing"];

        void Add(string pattern, int fighter)
        {
            text.Append(text.Length > 0 ? " " : string.Empty).Append(Name(battle, pattern, fighter));
        }
    }

    private string Name(Battle battle, string pattern, int fighter)
    {
        return pattern.Replace("{name}", figures[battle.Fighters[fighter].Name].Name, StringComparison.Ordinal);
    }

    private static string Fill(string text, string name, int number)
    {
        return text.Replace("{" + name + "}", number.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }
}
