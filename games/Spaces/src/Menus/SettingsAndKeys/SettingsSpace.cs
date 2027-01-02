// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.TileMaps;
using Shvlchck.TopDown;

namespace Shvlchck.Games.Spaces.Menus.SettingsAndKeys;

/// <summary>
/// A page for settings, and a room in which each of them does something. The settings are only for this room and are forgotten when the player
/// leaves it. The keys are the real ones.
/// </summary>
internal sealed class SettingsSpace : ISpace, IDisposable
{
    /// <summary>The name of the line that only this room has. The engine knows nothing about it.</summary>
    private const string ColorLine = "color";

    private readonly SpaceTools tools;
    private readonly SettingsSpaceFile file;
    private readonly SettingsScreen screen;
    private readonly MenuStyle style;
    private readonly MenuPainter painter;
    private readonly Font font;
    private readonly TileMap map;
    private readonly LevelCamera camera;
    private readonly ViewShake shake = new();
    private readonly Sound shakeSound;
    private SettingsMenu? page;
    private long stepNumber;

    public SettingsSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(SettingsSpaceFile.FileName, SettingsSpaceFile.Format);
        screen = tools.Data.Read(SettingsSpaceFile.PageFileName, SettingsScreen.Format);
        style = tools.Data.Read(MenusFile.FileName, MenusFile.Format).Style;
        map = TileMap.LoadFromAbove(tools.Data, SettingsSpaceFile.FileName, file.Map);
        Player = new Walker(map, file.Player, map.FindTile("player", SettingsSpaceFile.FileName).BottomCenter, tools.StepsPerSecond);
        camera = file.View.CreateCamera(map.Size, Player.Feet, tools.StepsPerSecond);

        // A game gives its own player files here. Then the settings are still there at the next start.
        Settings = new SettingsKeeper(
            new SafePlayerFiles(PlayerFiles.InMemory()), tools.Data.Read(SettingsSpaceFile.NewPlayerFileName, PlayerSettings.Format), screen);

        // A mistake in the page shows here, and not when somebody opens it.
        _ = CreatePage();
        _ = FindColor();
        font = Font.Load(tools.Data, style.Font, tools.Graphics);
        painter = new MenuPainter(style, font, tools.Graphics);
        shakeSound = Sound.Load(tools.Data, file.ShakeSound);
    }

    public Walker Player { get; }

    public SettingsKeeper Settings { get; }

    public bool IsPageOpen => page is not null;

    public bool IsShaking => shake.IsShaking;

    public bool KeepsAllKeys => IsPageOpen;

    public string TopText => IsPageOpen ? "" : file.TopText;

    public string HelpText => IsPageOpen ? "" : file.HelpText;

    public void Step(InputState input)
    {
        if (page is not null)
        {
            // The page changes and saves the settings itself.
            if (page.Step(new StepTime(stepNumber++, tools.StepsPerSecond), input).IsLeaving)
            {
                page = null;
            }

            return;
        }

        Player.Step(input.GetDirection("move-left", "move-right", "move-down", "move-up"));
        camera.Follow(Player.Feet, input.ScreenSize);
        shake.Step(1f / tools.StepsPerSecond);

        if (input.WasPressed("change"))
        {
            HitGround();
        }

        if (input.WasPressed("use"))
        {
            page = CreatePage();
        }
    }

    public void Draw(Frame frame, float blend)
    {
        if (page is not null)
        {
            frame.Clear(tools.Blocks.Look.Outside);
            painter.Draw(frame, page);
            return;
        }

        frame.UseCamera(camera.GetCamera(blend, frame.ScreenSize));
        frame.ShakeView(shake.GetOffset(blend));
        tools.Blocks.DrawMap(frame, map);
        Vector2 feet = Vector2.Lerp(Player.PreviousFeet, Player.Feet, blend);
        Vector2 size = new(file.Player.Box.TilesWide, file.Player.Box.TilesHigh);
        tools.Blocks.DrawBlock(frame, feet, size, FindColor(), Player.Facing.GetDirection());

        TextStyle sign = new() { LineHeight = file.SignLineHeight * Settings.Current.TextScale, Color = Color.White };
        painter.Write(frame, file.SignText, sign, style.DesignWidth / 2f, style.DesignHeight * 0.28f);
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Feet);
        state.Add("isShaking", IsShaking);
        page?.ReportState(state);
        Settings.Current.ReportState(state.AddGroup("ownSettings"));
    }

    public void Dispose()
    {
        font.Dispose();
    }

    private SettingsMenu CreatePage()
    {
        return new SettingsMenu(Settings, screen, style, player: null, tools.Keys);
    }

    private void HitGround()
    {
        PlayerSettings now = Settings.Current;
        tools.Mixer.PlayEffect(shakeSound, now.EffectsLoudness);

        // Some people get sick from shaking, so a setting turns it off. It changes no rule.
        if (now.IsCalm != true)
        {
            shake.Begin(file.ShakeTiles, file.ShakeSeconds);
        }
    }

    private Color FindColor()
    {
        string choice = Settings.GetChoice(ColorLine);
        return file.Colors.TryGetValue(choice, out Color color)
            ? color
            : throw DataMistake.In(SettingsSpaceFile.FileName, $"'colors' needs the choice '{choice}' of the page.");
    }
}
