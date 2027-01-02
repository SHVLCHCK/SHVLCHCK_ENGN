// 270101_code
// 270101_documentation
using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Core.Input;
using Shvlchck.Engine;
using Shvlchck.Walk.Playing;

namespace Shvlchck.Walk.Walks;

/// <summary>Walks through the menus and pages of Starter, plays one round and closes the window.</summary>
internal sealed class StarterWalk : GameWalk
{
    private const int RestingSteps = 20;

    private static readonly string[] MenuParts = ["Menus"];

    private readonly Dictionary<string, Func<Visit, Person, IEnumerable>> visits;

    public StarterWalk()
    {
        visits = new()
        {
            ["starter/title"] = VisitTitle,
            ["starter/settings"] = VisitSettings,
            ["starter/keys"] = VisitKeys,
            ["starter/manual"] = VisitManual,
            ["starter/round"] = PlayRound,
            ["starter/close-window"] = CloseWindow,
        };
    }

    public override string Name => "Starter";

    public override IReadOnlyList<Stop> Stops { get; } =
    [
        new("starter/title", "Title screen", "The menu with which a game begins.", MenuParts, Manner.Keyboard),
        new("starter/settings", "Settings", "Volumes, text size and the window.", MenuParts, Manner.Keyboard),
        new("starter/keys", "Keys and buttons", "The page on which players choose their own keys.", MenuParts, Manner.Gamepad),
        new("starter/manual", "How to play", "The manual inside the game.", ["Manuals", "Menus"], Manner.Mouse),
        new("starter/round", "One round", "From Play until the time is up.", MenuParts, Manner.Gamepad),
        new("starter/close-window", "Close the window", "The button at the top right corner of the window.", [], Manner.Mouse),
    ];

    public override Assembly GameAssembly { get; } = Assembly.Load("Starter");

    /// <remarks>
    /// The class of the game is not public, and new games are copies of Starter. So its project file does not name this program, and the
    /// class is found by its name.
    /// </remarks>
    public override Game CreateGame(GameStart start)
    {
        Type game = GameAssembly.GetType("Shvlchck.Games.Starter.StarterGame", throwOnError: true)!;
        return (Game)Activator.CreateInstance(game, start)!;
    }

    public override IEnumerable Visit(Visit visit, Person person)
    {
        yield return WaitForScreen(person, "title");
        yield return visits[visit.Stop.Name](visit, person);
    }

    /// <summary>Escape closes each page. From a round, the menu leads back to the title screen.</summary>
    public override IEnumerable GoHome(Person person)
    {
        const int MostPresses = 10;

        for (int press = 0; press < MostPresses && GetScreen(person.Look()) != "title"; press++)
        {
            bool isInMenu = GetScreen(person.Look()) is "paused" or "result";
            yield return isInMenu ? Choose(person, Manner.Keyboard, "title") : person.Press(InputControl.KeyEscape);
            yield return Person.Wait(4);
        }

        yield return WaitForScreen(person, "title");
    }

    private static string? GetScreen(JsonNode state)
    {
        return (string?)state["screen"];
    }

    private static string? GetSelected(JsonNode state)
    {
        return (string?)state["selectedMenuItem"];
    }

    private static IEnumerable WaitForScreen(Person person, string screen)
    {
        return person.WaitFor(state => GetScreen(state) == screen, $"The screen '{screen}'");
    }

    /// <summary>Chooses a line of a menu or page, as soon as the screen shows that it is selected.</summary>
    private static IEnumerable Choose(Person person, Manner manner, string item)
    {
        yield return manner == Manner.Mouse ? PointAtLine(person, item) : SelectLine(person, manner, item);
        yield return person.Press(Buttons.Find(person.Controls, manner == Manner.Mouse ? "menu-click" : "menu-select", manner));
    }

    private static IEnumerable SelectLine(Person person, Manner manner, string item)
    {
        const int MostLines = 20;

        for (int line = 0; line < MostLines && GetSelected(person.Look()) != item; line++)
        {
            yield return person.Press(Buttons.Find(person.Controls, "menu-down", manner), steps: 2);
        }

        yield return person.WaitFor(state => GetSelected(state) == item, $"The line '{item}'");
    }

    /// <summary>Moves the mouse down the middle of the window until the line lights up.</summary>
    private static IEnumerable PointAtLine(Person person, string item)
    {
        const int PixelsBetweenTries = 15;
        ScreenSize screen = person.ScreenSize;

        for (int y = 0; y < screen.Height && GetSelected(person.Look()) != item; y += PixelsBetweenTries)
        {
            yield return person.PointAt(new Vector2(screen.Width / 2f, y));
        }

        yield return person.WaitFor(state => GetSelected(state) == item, $"The line '{item}'");
    }

    private static IEnumerable Press(Visit visit, Person person, string action, int steps = 6)
    {
        InputControl control = Buttons.Find(person.Controls, action, visit.Stop.Manner);
        yield return person.Press(control, steps);
        yield return Person.Wait(4);
        visit.WriteDown(person, action, ControlNames.GetUsualName(control));
    }

    private static IEnumerable Show(Visit visit, Person person)
    {
        yield return Person.Wait(RestingSteps);
        visit.Picture = person.TakePicture();
    }

    private static IEnumerable VisitTitle(Visit visit, Person person)
    {
        foreach (string action in new[] { "menu-down", "menu-down", "menu-up", "menu-up" })
        {
            yield return Press(visit, person, action);
        }

        yield return Show(visit, person);
    }

    private static IEnumerable VisitSettings(Visit visit, Person person)
    {
        yield return Choose(person, visit.Stop.Manner, "settings");
        yield return WaitForScreen(person, "settings");
        visit.WriteDown(person, "open the settings");

        // The first line is a volume. It is put back, so that the other stops are not quieter.
        yield return Press(visit, person, "menu-left");
        yield return Show(visit, person);
        yield return Press(visit, person, "menu-right");

        yield return Press(visit, person, "menu-back");
        yield return WaitForScreen(person, "title");
    }

    private static IEnumerable VisitKeys(Visit visit, Person person)
    {
        yield return Choose(person, visit.Stop.Manner, "settings");
        yield return WaitForScreen(person, "settings");
        yield return Choose(person, visit.Stop.Manner, "keys");
        yield return person.WaitFor(state => state["isListening"] is not null, "The page with the keys");
        visit.WriteDown(person, "open the keys");

        // It asks for a new button. Escape changes nothing.
        yield return Press(visit, person, "menu-select");
        yield return Show(visit, person);
        yield return person.Press(InputControl.KeyEscape);
        yield return person.WaitFor(state => (bool?)state["isListening"] == false, "The end of the question for a key");

        yield return Press(visit, person, "menu-back");
        yield return Press(visit, person, "menu-back");
        yield return WaitForScreen(person, "title");
    }

    private static IEnumerable VisitManual(Visit visit, Person person)
    {
        yield return Choose(person, visit.Stop.Manner, "manual");
        yield return WaitForScreen(person, "manual");
        visit.WriteDown(person, "open the manual");
        yield return Show(visit, person);
        yield return Press(visit, person, "menu-down");
        yield return Press(visit, person, "menu-back");
        yield return WaitForScreen(person, "title");
    }

    private static IEnumerable PlayRound(Visit visit, Person person)
    {
        const int StepsToTheEdge = 90;
        const int StepsOfOneRound = 20 * 60;

        yield return Choose(person, visit.Stop.Manner, "play");
        yield return WaitForScreen(person, "playing");

        foreach (string action in new[] { "move-right", "move-up", "move-left" })
        {
            yield return Press(visit, person, action, StepsToTheEdge);
        }

        yield return Show(visit, person);
        yield return Press(visit, person, "pause");
        yield return WaitForScreen(person, "paused");
        yield return Choose(person, visit.Stop.Manner, "continue");
        yield return WaitForScreen(person, "playing");

        yield return person.WaitFor(state => GetScreen(state) == "result", "The end of the round", StepsOfOneRound);
        visit.WriteDown(person, "wait until the time is up");
        yield return Choose(person, visit.Stop.Manner, "title");
        yield return WaitForScreen(person, "title");
    }

    /// <summary>The window closes in the same step, so a person who still waits afterwards got lost.</summary>
    private static IEnumerable CloseWindow(Visit visit, Person person)
    {
        yield return Show(visit, person);
        visit.WriteDown(person, "close the window");
        person.CloseWindow();
        yield return person.WaitFor(_ => false, "The end of the game");
    }
}
