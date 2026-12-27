// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.TurnedEarth.Files;

/// <summary>The contents of <c>hud.json</c>: the texts and buttons over a battle.</summary>
internal sealed record HudFile
{
    public const string FileName = "hud.json";

    public static DataFormat<HudFile> Format { get; } = new(
        "hud", version: 1, "The texts and buttons on the screen while a battle goes on.", TurnedEarthJson.Default.HudFile);

    [DataValue("The font.", FileExtension = ".json")]
    public required string Font { get; init; }

    [DataValue("The width of the picture that all places and sizes are for. It fits itself into every window.", Minimum = 100, Maximum = 10000)]
    public required float DesignWidth { get; init; }

    [DataValue("The height of that picture.", Minimum = 100, Maximum = 10000)]
    public required float DesignHeight { get; init; }

    [DataValue("The color behind the texts and buttons.")]
    public required Color PanelColor { get; init; }

    [DataValue("The space between the edge of a panel and its text.", Minimum = 0, Maximum = 200)]
    public required float PanelMargin { get; init; }

    [DataValue("The panel that says whose turn it is. {side} is the side, and {round} the round.")]
    public required HudPanel Turn { get; init; }

    [DataValue("The panel about whoever the player points at. {name}, {ground}, {hearts}, {mostHearts}, {steps} and {strike} are replaced.")]
    public required HudPanel Somebody { get; init; }

    [DataValue("The panel that says what a press will do. {text} is one of the texts below.")]
    public required HudPanel Offer { get; init; }

    [DataValue("The panel for whoever changes the data files. {text} is what it has to say.")]
    public required HudPanel Notice { get; init; }

    [DataValue("The buttons.")]
    public required HudButtons Buttons { get; init; }

    [DataValue("What the texts say.")]
    public required HudTexts Texts { get; init; }
}

/// <summary>A panel with a text.</summary>
internal sealed record HudPanel
{
    [DataValue("The left edge.", Minimum = 0, Maximum = 10000)]
    public required float X { get; init; }

    [DataValue("The top edge.", Minimum = 0, Maximum = 10000)]
    public required float Y { get; init; }

    [DataValue("The width. A longer text goes on in the next line, and the panel becomes higher.", Minimum = 10, Maximum = 10000)]
    public required float Width { get; init; }

    [DataValue("True when the panel grows up from its place, and not down. Then 'y' is its lower edge.")]
    public required bool GrowsUp { get; init; }

    [DataValue("The text.")]
    public required string Text { get; init; }

    [DataValue("The size and color of the text.")]
    public required TextStyle Style { get; init; }
}

/// <summary>The buttons for the mouse. Each has a key and a gamepad button too.</summary>
internal sealed record HudButtons
{
    [DataValue("Takes back the way of the chosen one.")]
    public required HudButton TakeBack { get; init; }

    [DataValue("Lets the chosen one do nothing more in this turn.")]
    public required HudButton Finish { get; init; }

    [DataValue("Ends the turn of the whole side.")]
    public required HudButton EndTurn { get; init; }

    [DataValue("The size and color of their texts.")]
    public required TextStyle Style { get; init; }

    [DataValue("The color of a button.")]
    public required Color Color { get; init; }

    [DataValue("The color of the button below the mouse.")]
    public required Color PointedColor { get; init; }

    [DataValue("How much of the colors is left for a button that does nothing now.", Minimum = 0, Maximum = 1)]
    public required float IdleShare { get; init; }
}

/// <summary>One button.</summary>
internal sealed record HudButton
{
    [DataValue("What it says.")]
    public required string Text { get; init; }

    [DataValue("The left edge.", Minimum = 0, Maximum = 10000)]
    public required float X { get; init; }

    [DataValue("The top edge.", Minimum = 0, Maximum = 10000)]
    public required float Y { get; init; }

    [DataValue("The width.", Minimum = 1, Maximum = 10000)]
    public required float Width { get; init; }

    [DataValue("The height.", Minimum = 1, Maximum = 10000)]
    public required float Height { get; init; }
}

/// <summary>What the panels say. Names in braces are replaced.</summary>
internal sealed record HudTexts
{
    [DataValue("The name of the villagers' side.")]
    public required string Villagers { get; init; }

    [DataValue("The name of the raiders' side.")]
    public required string Raiders { get; init; }

    [DataValue("Nobody is chosen, and there is nothing to choose at this tile.")]
    public required string ChooseSomebody { get; init; }

    [DataValue("Somebody is chosen, and there is nothing for them to do at this tile. {who} is their name.")]
    public required string ChooseTile { get; init; }

    [DataValue("The chosen one has gone, and nobody is near enough to strike. {who} is their name.")]
    public required string NothingLeft { get; init; }

    [DataValue("A press chooses somebody. {who} is their name.")]
    public required string Choose { get; init; }

    [DataValue("A press lets somebody go. {who} is their name, {steps} the steps it takes, and {mostSteps} the steps they have.")]
    public required string Go { get; init; }

    [DataValue("Somebody goes before they strike. {who} is their name, and {steps} the steps it takes.")]
    public required string GoFirst { get; init; }

    [DataValue("A press strikes. {who} strikes {whom} with a {strike}, which takes {hearts} of {left} hearts.")]
    public required string Strike { get; init; }

    [DataValue("Whoever is struck is out. {whom} is their name.")]
    public required string Out { get; init; }

    [DataValue("Whoever is struck is pushed one tile. {whom} is their name.")]
    public required string Pushed { get; init; }

    [DataValue("Whoever is struck is pushed against something. {whom} is their name, and {more} of the hearts are for that.")]
    public required string PushedAgainst { get; init; }

    [DataValue("The proposal waits for a second press.")]
    public required string Confirm { get; init; }

    [DataValue("The end of the turn waits for a second press. {count} is how many could still do something.")]
    public required string ConfirmEndOfTurn { get; init; }

    [DataValue("The key that reads the data files again has worked.")]
    public required string DataWasReadAgain { get; init; }

    [DataValue("The data files were read again, and the battle began anew, because its map or its people have changed.")]
    public required string BattleBeganAgain { get; init; }

    [DataValue("How long these two stay on the screen.", Minimum = 0.1, Maximum = 60)]
    public required float NoticeSeconds { get; init; }
}
