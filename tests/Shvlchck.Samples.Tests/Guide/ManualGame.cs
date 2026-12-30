// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Manuals;
using Shvlchck.Menus;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Time passes, and the player can stop it to read the manual.</summary>
internal sealed class ManualGame : Game
{
    private readonly GameData data;
    private readonly KeysFile menus;
    private readonly ManualScreen screen;
    private readonly GameManual manual;
    private readonly SettingsKeeper settings;
    private readonly ControlsKeeper keys;
    private GameDevices? devices;
    private MenuPainter? painter;
    private ManualMenu? page;

    public ManualGame(GameStart start)
    {
        data = start.Data;
        menus = data.Read("keys.json", KeysFile.Format);
        screen = data.Read(ManualScreen.FileName, ManualScreen.Format);

        // This reads the whole manual, so a mistake in it stops the game here and not later.
        manual = GameManual.Open(data);

        SafePlayerFiles files = new(start.PlayerFiles);
        settings = new SettingsKeeper(files, data.Read(PlayerSettings.FileName, PlayerSettings.Format));
        keys = new ControlsKeeper(files, start.Controls, menus.Page);
    }

    public float Seconds { get; private set; }

    public bool IsReading { get; private set; }

    public ManualMenu Page => page!;

    protected override void Load(GameDevices gameDevices)
    {
        devices = gameDevices;
        painter = new MenuPainter(menus.Style, Font.Load(data, menus.Style.Font, devices.Graphics), devices.Graphics);
        Font font = Font.Load(data, screen.Font, devices.Graphics);
        page = new ManualMenu(manual, screen, menus.Style, font, devices.Graphics, settings, keys);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (IsReading)
        {
            ManualMenuResponse response = page!.Step(time, input);

            // The page asked the player already.
            if (response.AddressToOpen is string address)
            {
                devices!.Window.ShowWebPage(address);
            }

            IsReading = !response.IsLeaving;
        }
        else if (input.WasPressed("pause"))
        {
            // With the name of a page, such as page.Open("#tips"), it begins there.
            page!.Open();
            IsReading = true;
        }
        else
        {
            Seconds += time.StepSeconds;
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.06f, 0.16f, 0.13f));

        if (IsReading)
        {
            painter!.Draw(frame, page!);
        }
        else
        {
            painter!.Write(frame, $"{Seconds:0} seconds", menus.Style.Note, menus.Style.DesignWidth / 2f, 60f);
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("seconds", Seconds);

        if (IsReading)
        {
            page!.ReportState(state);
        }
    }
}
