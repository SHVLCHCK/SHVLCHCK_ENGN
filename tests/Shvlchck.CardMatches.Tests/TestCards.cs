// 270102_code
// 270102_documentation
namespace Shvlchck.CardMatches.Tests;

/// <summary>Writes cards for <see cref="TestGames.Add"/>. All of them cost nothing.</summary>
internal static class TestCards
{
    public static string Creature(string name, string abilities = "", int attack = 2, int health = 2, string more = "")
    {
        return $$""" "{{name}}": { "title": "A", "kind": "creature", "attack": {{attack}}, "health": {{health}}, {{more}} "abilities": [{{abilities}}] } """;
    }

    /// <summary>A card with the name "cycler", whose ability costs a shard. Another one of its abilities gives the shard back.</summary>
    public static string CreatePaidByItself()
    {
        string use = Use("\"shards\": 1", Damage(1, "thisCard") + "," + Heal(1, "thisCard"));
        return Creature("cycler", use + "," + When("damaged", """{ "do": "addExtraShards", "amount": 1 }"""));
    }

    /// <summary>A card of another kind that stays on the table, or that is used up.</summary>
    public static string Other(string name, string kind, string abilities)
    {
        return $$""" "{{name}}": { "title": "A", "kind": "{{kind}}", "abilities": [{{abilities}}] } """;
    }

    /// <summary>A card that does something when it is played, and is used up.</summary>
    public static string Trick(string name, string effects)
    {
        return Other(name, "trick", When("played", effects));
    }

    public static string When(string moment, string effects, string condition = "")
    {
        return $$"""{ "kind": "moment", "when": "{{moment}}", {{If(condition)}} "effects": [{{effects}}] }""";
    }

    public static string Use(string price, string effects, string condition = "")
    {
        return $$"""{ "kind": "used", {{price}}, {{If(condition)}} "effects": [{{effects}}] }""";
    }

    public static string Always(string effects, string condition = "")
    {
        return $$"""{ "kind": "always", {{If(condition)}} "effects": [{{effects}}] }""";
    }

    public static string Damage(int amount, string target)
    {
        return $$"""{ "do": "damage", "amount": {{amount}}, "target": "{{target}}" }""";
    }

    /// <summary>Gives the player of the card life, which a test can read easily.</summary>
    public static string Heal(int amount, string target = "you")
    {
        return $$"""{ "do": "heal", "amount": {{amount}}, "target": "{{target}}" }""";
    }

    public static string Strengthen(int attack, int health, string target, bool thisTurn = false)
    {
        return $$"""{ "do": "strengthen", "attack": {{attack}}, "health": {{health}}, "target": "{{target}}", "thisTurn": {{(thisTurn ? "true" : "false")}} }""";
    }

    /// <summary>An effect on cards that has nothing but its target.</summary>
    public static string Do(string action, string target)
    {
        return $$"""{ "do": "{{action}}", "target": "{{target}}" }""";
    }

    private static string If(string condition)
    {
        return condition.Length == 0 ? "" : $$""" "if": { {{condition}} }, """;
    }
}
