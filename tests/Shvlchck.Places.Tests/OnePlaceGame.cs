// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.Placeholders;

namespace Shvlchck.Places.Tests;

/// <summary>Plays one place of Common Ground without the map and the menus around it.</summary>
/// <param name="start">What the engine gives to a game.</param>
/// <param name="create">Makes the place.</param>
internal sealed class OnePlaceGame(GameStart start, Func<SpaceTools, ISpace> create) : Game
{
    private ISpace? space;

    protected override void Load(GameDevices devices)
    {
        int stepsPerSecond = start.Data.ReadGameFile().StepsPerSecond;
        space = create(new SpaceTools(
            start.Data,
            devices.Window,
            start.PlayerFiles,
            devices.Graphics,
            new PlaceholderPainters(start.Data, devices.Graphics, stepsPerSecond),
            devices.Mixer,
            start.Random,
            stepsPerSecond,
            start.ShowsBoxes,
            NameControls: text => text,
            Keys: CreateKeys()));
    }

    protected override void Update(StepTime time, InputState input)
    {
        space!.Step(input);
    }

    protected override void Draw(Frame frame)
    {
        space!.Draw(frame, frame.Blend);
    }

    protected override void ReportState(GameState state)
    {
        space!.ReportState(state);
    }

    /// <summary>The page for the keys, with the actions that the new game has.</summary>
    private ControlsKeeper CreateKeys()
    {
        ControlsScreen page = start.Data.Read(MenusFile.FileName, MenusFile.Format).Keys;
        ChangeableAction[] actions = [.. page.Actions.Where(action => start.Controls.ActionNames.Contains(action.Action))];
        return new ControlsKeeper(new SafePlayerFiles(start.PlayerFiles), start.Controls, page with { Actions = actions });
    }
}
