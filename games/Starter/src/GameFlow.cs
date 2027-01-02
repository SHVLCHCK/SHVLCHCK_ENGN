// 270101_code
// 270101_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Menus;

namespace Shvlchck.Games.Starter;

/// <summary>What the player sees.</summary>
internal enum GameScreen
{
    Title,
    Playing,
    Paused,
    Result,

    /// <summary>The page on which players change their settings, with the one for keys and buttons.</summary>
    Settings,

    /// <summary>The page on which players read the manual.</summary>
    Manual,
}

/// <summary>Leads from the title screen into a round and back. It knows nothing about pictures or sounds, or which key does what.</summary>
internal sealed class GameFlow : MenuFlow<GameScreen, MenuAction>
{
    private readonly MenusFile menus;
    private readonly RulesFile rules;

    /// <param name="menus">The texts and places of the menus.</param>
    /// <param name="rules">The numbers of a round.</param>
    /// <param name="pages">The pages that every game has.</param>
    /// <exception cref="ShvlchckException">Thrown when a menu has a mistake, such as no lines.</exception>
    public GameFlow(MenusFile menus, RulesFile rules, PlayerPages pages)
        : base(pages)
    {
        this.menus = menus;
        this.rules = rules;
        Match = new Match(rules);
        Begin(GameScreen.Title);
    }

    /// <summary>The round that is played now, or the one that ended last.</summary>
    public Match Match { get; private set; }

    /// <summary>True when the thing ran into an edge in the last step.</summary>
    public bool HasBumped { get; private set; }

    /// <summary>Plays one step. It steps either the menu or the round, so that one button press never does both.</summary>
    /// <param name="direction">Where the player steers. Each part is from -1 to 1, and Y points up.</param>
    /// <param name="input">What the player does in the menus.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(Vector2 direction, in MenuInput input, float seconds)
    {
        HasBumped = false;
        ForgetRequests();

        if (Menu is null)
        {
            StepRound(direction, input, seconds);
        }
        else
        {
            StepMenus(input);
        }
    }

    /// <summary>The text below the heading of the menu, with the numbers of the round in it.</summary>
    public string? GetNote()
    {
        return Menu?.Screen.Note?.Replace("{bumps}", Match.Bumps.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    private void StepRound(Vector2 direction, in MenuInput input, float seconds)
    {
        if (input.IsPausePressed || input.WasFocusLost)
        {
            Open(GameScreen.Paused);
            return;
        }

        Match.Step(direction, seconds);
        HasBumped = Match.HasBumped;

        if (Match.IsOver)
        {
            Open(GameScreen.Result);
        }
    }

    private void StepMenus(in MenuInput input)
    {
        if (Screen == GameScreen.Paused && (input.IsPausePressed || input.IsBackPressed))
        {
            Open(GameScreen.Playing);
            return;
        }

        if (StepMenu(input) is MenuAction action)
        {
            Do(action);
        }
    }

    private void Do(MenuAction action)
    {
        switch (action)
        {
            case MenuAction.Play:
                Match = new Match(rules);
                Open(GameScreen.Playing);
                break;

            case MenuAction.Continue:
                Open(GameScreen.Playing);
                break;

            case MenuAction.Title:
                Match = new Match(rules);
                Open(GameScreen.Title);
                break;

            case MenuAction.Manual:
                OpenManual(GameScreen.Manual);
                break;

            case MenuAction.Settings:
                OpenSettings(GameScreen.Settings);
                break;

            case MenuAction.Licenses:
                AreLicensesRequested = true;
                break;

            case MenuAction.Quit:
                IsQuitRequested = true;
                break;
        }
    }

    protected override MenuScreen<MenuAction>? FindMenu(GameScreen screen)
    {
        return screen switch
        {
            GameScreen.Title => menus.Title,
            GameScreen.Paused => menus.Paused,
            GameScreen.Result => menus.Result,
            _ => null,
        };
    }
}
