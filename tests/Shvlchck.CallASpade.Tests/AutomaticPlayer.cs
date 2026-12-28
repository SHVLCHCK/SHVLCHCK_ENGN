// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Drawing;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;

namespace Shvlchck.CallASpade.Tests;

/// <summary>Plays the side in front as a careful computer would, only with what a player could press or point at.</summary>
internal sealed class AutomaticPlayer
{
    private static readonly ScreenSize Screen = new(1280, 720);

    private readonly HeadlessGame<CallASpadeGame> game;
    private readonly bool usesMouse;

    /// <summary>What to look at after every step that the player plays.</summary>
    public Action? AfterStep { get; init; }

    /// <summary>True to go through what is said, line by line, instead of skipping it.</summary>
    public bool Listens { get; init; }

    /// <summary>Who spoke, in the order of the lines that were listened to.</summary>
    public List<string> Heard { get; } = [];

    /// <summary>Goes through what is said now.</summary>
    public void Talk()
    {
        if (!Listens)
        {
            game.SkipTalk();
            return;
        }

        for (int count = 0; game.Game.Flow.Screen == GameScreen.Talking; count++)
        {
            Assert.True(count < 2000, "The talking does not end.");

            if (game.Game.CurrentTalk?.Who is string who && (Heard.Count == 0 || Heard[^1] != who))
            {
                Heard.Add(who);
            }

            Play("press choose\nwait 5 steps");
        }
    }

    public AutomaticPlayer(HeadlessGame<CallASpadeGame> game, bool usesMouse)
    {
        this.game = game;
        this.usesMouse = usesMouse;
    }

    /// <summary>Plays the game that is on the table to its end.</summary>
    public void PlayToTheEnd()
    {
        for (int count = 0; game.Game.Flow.Screen == GameScreen.Playing; count++)
        {
            Assert.True(count < 2000, "The game does not end.");

            if (game.Game.Desk.IsComputersTurn)
            {
                Play("wait 20 steps");
            }
            else
            {
                PlayACard();
            }
        }

        Talk();
        Assert.Equal(GameScreen.DuelOver, game.Game.Flow.Screen);
    }

    /// <summary>Gives the card that it would play now. It follows from the table alone.</summary>
    public static DuelCommand Choose(Duel duel)
    {
        DuelPlanner planner = TestFiles.Game.Planning.CreatePlanner(duel.Setup, ComputerLevel.Hard);
        SideView view = new(duel.Setup, duel.Turn);
        view.Update(duel);
        planner.Begin(view, new RandomNumbers(duel.PlayedCount));

        while (!planner.IsDone)
        {
            planner.Step(10_000);
        }

        return planner.Commands[0];
    }

    public void PlayACard()
    {
        Duel duel = game.Game.Desk.Duel;
        DuelCommand command = Choose(duel);
        int played = duel.PlayedCount;

        if (usesMouse)
        {
            PlayWithTheMouse(command);
        }
        else
        {
            PlayWithTheKeys(command);
        }

        Assert.Equal(played + 1, duel.PlayedCount);
    }

    private void Play(string script)
    {
        game.Play(script, AfterStep);
    }

    private void PlayWithTheKeys(DuelCommand command)
    {
        DuelDesk desk = game.Game.Desk;
        PressUntil("press next", () => desk.Drag.Pointed == command.Card);
        Play("press choose");

        if (command.Hole != Duel.EveryHole)
        {
            PressUntil("press next", () => desk.TargetHole == command.Hole);
        }

        Play("press choose");

        if (desk.Question is not null)
        {
            PressUntil(desk.Question.Value.Digs < command.Digs ? "press next" : "press previous", () => desk.Question?.Digs == command.Digs);
            Play("press choose");
        }
    }

    private void PressUntil(string key, Func<bool> isThere)
    {
        for (int count = 0; !isThere(); count++)
        {
            Assert.True(count < 12, $"'{key}' does not get there.");
            Play(key);
        }
    }

    private void PlayWithTheMouse(DuelCommand command)
    {
        DuelDesk desk = game.Game.Desk;
        ReadOnlySpan<byte> hand = desk.Duel.GetHand(desk.Duel.Turn);
        Vector3 card = desk.Layout.GetHandPose(desk.Duel.Turn, hand.IndexOf((byte)command.Card), hand.Length).Position;
        int hole = command.Hole == Duel.EveryHole
            ? Enumerable.Range(0, Duel.HoleCount).First(desk.Duel.IsOpen)
            : command.Hole;
        Play(
            $"""
            {MoveMouse(OnScreen(card))}
            wait 1 step
            hold grab for 1 step
            {MoveMouse(OnScreen(desk.Layout.GetHoleCenter(hole)))}
            hold grab for 2 steps
            wait 1 step
            """);

        if (desk.Question is not null)
        {
            int index = command.Digs - desk.Duel.Setup.Numbers.ClawLeast;
            int count = desk.Duel.Setup.Numbers.ClawMost - desk.Duel.Setup.Numbers.ClawLeast + 1;
            Vector2 number = new HudLayout(TestFiles.Game.Hud).GetDepthCorner(index, count) + new Vector2(5f);
            Play($"{MoveMouse(number)}\npress grab");
        }
    }

    private Vector2 OnScreen(Vector3 place)
    {
        return game.Game.Desk.Layout.Camera.WorldToScreen(place, Screen) ?? throw new InvalidOperationException("The place is behind the camera.");
    }

    private static string MoveMouse(Vector2 place)
    {
        return FormattableString.Invariant($"move mouse to {(int)place.X} {(int)place.Y}");
    }
}
