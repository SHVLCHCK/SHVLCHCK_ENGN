// 270101_code
// 270101_documentation
using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Shvlchck.Core;
using Shvlchck.Core.Input;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Map;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Menus;
using Shvlchck.Walk.Playing;

namespace Shvlchck.Walk.Walks;

/// <summary>Walks from the map of Common Ground into every space that is built, and presses each button that the space explains.</summary>
/// <remarks>The list of the spaces is the one of the game, so a new space is part of the walk without a line here.</remarks>
internal sealed partial class SpacesWalk : GameWalk
{
    /// <summary>The name of the stop on the map itself.</summary>
    public const string MapStop = "spaces/map";

    private const string Prefix = "spaces/";
    private const string BackToMap = "back-to-map";
    private const string Pause = "pause";

    /// <summary>A space may open something one line after the other, such as a conversation.</summary>
    private const int MostPressesToClose = 30;

    private const int MostStepsUntilARaceBegins = 600;

    /// <summary>How long the person waits between two buttons.</summary>
    private const int StepsBetweenButtons = 15;

    /// <summary>How long they wait on top of it after an attack, because the next one only begins when it is over.</summary>
    private const int StepsUntilAnAttackIsOver = 30;

    /// <summary>How long a picture gets to come to rest, in steps of the game.</summary>
    private const int RestingSteps = 30;

    private static readonly string[] Attacks = ["sword", "arrow", "fireball", "lightning"];

    /// <summary>What a space explains in words, and not with the name of an action.</summary>
    private static readonly Dictionary<string, InputControl[]> ExplainedInWords = new()
    {
        ["menus/buttons-for-editors"] = [InputControl.KeyTab, InputControl.KeyTab, InputControl.KeyEnter, InputControl.MouseLeft],
    };

    private readonly MapLook look;
    private SpacesGame? game;

    /// <param name="sourceFolder">The folder <c>games/Spaces/src</c>.</param>
    public SpacesWalk(string sourceFolder)
    {
        using GameData data = GameData.Open(GameAssembly);
        look = data.Read(MapLook.FileName, MapLook.Format);
        Stops =
        [
            new Stop(MapStop, "The map", "All spaces, from which the walk begins.", ["Menus"], Manner.Keyboard),
            .. SpaceList.Everything.Where(space => space.Create is not null).Select(space => CreateStop(space, sourceFolder)),
        ];
    }

    public override string Name => "Common Ground";

    public override IReadOnlyList<Stop> Stops { get; }

    public override Assembly GameAssembly => typeof(SpacesGame).Assembly;

    private SpacesGame Game => game ?? throw new InvalidOperationException("The walk begins only when the game is open.");

    public override Game CreateGame(GameStart start)
    {
        game = new SpacesGame(start);
        return game;
    }

    public override IEnumerable Visit(Visit visit, Person person)
    {
        yield return person.WaitFor(IsOnMap, "The map");

        if (visit.Stop.Name == MapStop)
        {
            yield return Person.Wait(RestingSteps);
            visit.WriteDown(person, "look at the map");
            visit.Picture = person.TakePicture();
            yield break;
        }

        string space = visit.Stop.Name[Prefix.Length..];
        yield return GoInto(space, visit.Stop.Manner, person);
        yield return Person.Wait(RestingSteps);
        yield return person.WaitFor(HasRaceBegun, "The start of the race", MostStepsUntilARaceBegins);
        visit.WriteDown(person, "go in");

        yield return PressExplained(visit, person);
        yield return Person.Wait(RestingSteps);
        visit.Picture = person.TakePicture();

        yield return PauseAndGoOn(visit, person);
        yield return Press(visit, person, BackToMap);
        yield return person.WaitFor(IsOnMap, "The map");
    }

    /// <summary>Escape closes each page and menu, and leads from a space to the map.</summary>
    public override IEnumerable GoHome(Person person)
    {
        const int MostPresses = 10;

        for (int press = 0; press < MostPresses && !IsOnMap(person.Look()); press++)
        {
            yield return person.Press(InputControl.KeyEscape);
            yield return Person.Wait(4);
        }

        yield return person.WaitFor(IsOnMap, "The way back to the map");
    }

    private static Stop CreateStop(SpaceEntry space, string sourceFolder)
    {
        string name = Prefix + space.Name;
        IReadOnlyList<string> parts = UsedParts.Find(Path.Combine(sourceFolder, UsedParts.GetFolder(space.Name)));
        string title = SpaceList.All.FirstOrDefault(parent => parent.Subspaces.Contains(space)) is SpaceEntry parent
            ? $"{parent.Title}: {space.Title}"
            : space.Title;
        return new Stop(name, title, space.Says, parts, Stop.ChooseManner(name));
    }

    private static bool IsOnMap(JsonNode state)
    {
        return (string?)state["screen"] == "map";
    }

    /// <summary>Before the start, the buttons of a car do nothing. Everywhere else there is nothing to wait for.</summary>
    private static bool HasRaceBegun(JsonNode state)
    {
        return state["race"]?["secondsUntilStart"] is not JsonNode seconds || seconds.GetValue<double>() <= 0.0;
    }

    private IEnumerable GoInto(string space, Manner manner, Person person)
    {
        SpaceMap map = Game.Flow.Map.Map;
        MapPlace goal = map.Places.First(place => place.Entry?.Name == space);

        if (manner == Manner.Mouse)
        {
            yield return person.PointAt(DesignFit.Create(look.DesignWidth, look.DesignHeight, person.ScreenSize).ToScreen(goal.Box.Center));
        }
        else
        {
            yield return PressArrows(map, goal, manner, person);
        }

        yield return person.WaitFor(state => (string?)state["selectedPlace"] == space, $"The box of '{space}' on the map");
        yield return person.Press(Buttons.Find(person.Controls, manner == Manner.Mouse ? "menu-click" : "menu-select", manner));
        yield return person.WaitFor(
            state => (string?)state["screen"] == "playing" && (string?)state["space"] == space, $"The space '{space}'");

        // Clicks in the space go into the middle of its picture.
        ScreenSize screen = person.ScreenSize;
        yield return person.PointAt(new Vector2(screen.Width, screen.Height) / 2f);
    }

    private IEnumerable PressArrows(SpaceMap map, MapPlace goal, Manner manner, Person person)
    {
        IReadOnlyList<MapSide> way = MapWay.Find(map, Game.Flow.Map.Selected, goal)
            ?? throw new LostException($"The arrow keys do not lead to '{goal}' on the map.");

        foreach (MapSide direction in way)
        {
            string action = direction switch
            {
                MapSide.Above => "menu-up",
                MapSide.Below => "menu-down",
                MapSide.Left => "menu-left",
                _ => "menu-right",
            };
            yield return person.Press(Buttons.Find(person.Controls, action, manner), steps: 2);
        }
    }

    /// <summary>A space may explain another button after one is pressed, so its words are read again each time.</summary>
    private IEnumerable PressExplained(Visit visit, Person person)
    {
        HashSet<string> pressed = [BackToMap, Pause];

        while (FindExplained(person.Controls).FirstOrDefault(action => !pressed.Contains(action)) is string action)
        {
            bool hadWords = Game.Space!.HelpText.Length > 0;
            pressed.Add(action);
            yield return Press(visit, person, action);
            yield return ClosePage(action, hadWords, visit, person);
        }

        foreach (InputControl control in ExplainedInWords.GetValueOrDefault(visit.Stop.Name[Prefix.Length..], []))
        {
            yield return PressAndWrite(visit, person, "press", control);
        }
    }

    private IEnumerable<string> FindExplained(ChosenControls controls)
    {
        ISpace space = Game.Space!;
        return ActionInBraces().Matches($"{space.TopText}\n{space.HelpText}")
            .Select(match => match.Groups[1].Value)
            .Where(action => controls.ActionNames.Contains(action));
    }

    private static IEnumerable Press(Visit visit, Person person, string action)
    {
        InputControl control = Buttons.Find(person.Controls, action, visit.Stop.Manner);

        if (FindCompanion(visit.Stop.Name, action) is string companion)
        {
            yield return person.Hold(Buttons.Find(person.Controls, companion, visit.Stop.Manner));
            yield return Person.Wait(StepsBetweenButtons);
        }

        yield return PressAndWrite(visit, person, action, control, Buttons.IsWalking(action) ? 20 : 6);
        person.LetGo();
    }

    /// <summary>Finds what has to be held so that a button does something, or null. A car only steers while it drives.</summary>
    private static string? FindCompanion(string stopName, string action)
    {
        return action switch
        {
            "walk-slowly" => "move-right",
            "move-left" or "move-right" when stopName.StartsWith(Prefix + "racing/", StringComparison.Ordinal) => "move-up",
            _ => null,
        };
    }

    /// <summary>Looks at the screen right after the press, because the stroke of a sword is over soon. What comes later shows at the next press.</summary>
    private static IEnumerable PressAndWrite(Visit visit, Person person, string action, InputControl control, int steps = 6)
    {
        yield return person.Press(control, steps);
        visit.WriteDown(person, action, ControlNames.GetUsualName(control));
        yield return Person.Wait(StepsBetweenButtons);

        if (Attacks.Contains(action))
        {
            // Lightning takes a moment to strike.
            visit.WriteDown(person, $"{action}, a moment later");
            yield return Person.Wait(StepsUntilAnAttackIsOver);
        }
    }

    /// <summary>Closes what a button opened. Then the space writes its help again.</summary>
    private IEnumerable ClosePage(string action, bool hadWords, Visit visit, Person person)
    {
        for (int press = 0; press < MostPressesToClose; press++)
        {
            bool keepsKeys = Game.Space!.KeepsAllKeys;

            if (!keepsKeys && (!hadWords || Game.Space.HelpText.Length > 0))
            {
                yield break;
            }

            yield return person.Press(Buttons.Find(person.Controls, keepsKeys ? "menu-back" : action, visit.Stop.Manner));
            yield return Person.Wait(8);
        }

        throw new LostException($"What '{action}' opened did not close again.");
    }

    private IEnumerable PauseAndGoOn(Visit visit, Person person)
    {
        if (!Game.Space!.HelpText.Contains("{" + Pause + "}", StringComparison.Ordinal))
        {
            yield break;
        }

        yield return Press(visit, person, Pause);
        yield return person.WaitFor(state => (string?)state["screen"] == "paused", "The pause");
        yield return person.Press(Buttons.Find(person.Controls, Pause, visit.Stop.Manner));
        yield return person.WaitFor(state => (string?)state["screen"] == "playing", "The space after the pause");
    }

    [GeneratedRegex(@"\{([a-z0-9-]+)\}")]
    private static partial Regex ActionInBraces();
}
