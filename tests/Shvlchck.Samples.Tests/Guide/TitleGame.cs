// 270102_code
// 270102_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Menus;
using Shvlchck.PaintedPlaces;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A title screen with a painting that lives, and a menu with a look of its own.</summary>
internal sealed class TitleGame(GameStart start) : Game
{
    private readonly GameData data = start.Data;
    private PaintedView? view;
    private MenuPainter? painter;
    private Menu<MenuAction>? menu;

    /// <summary>Whether the player wants less movement.</summary>
    public bool IsCalm { get; set; }

    protected override void Load(GameDevices devices)
    {
        MenusFile menus = data.Read("menus.json", MenusFile.Format);
        view = PaintedView.Load(data, "title-view.json", devices.Graphics, data.ReadGameFile().StepsPerSecond);
        painter = MenuPainter.Load(data, menus.Style, devices.Graphics);
        menu = new Menu<MenuAction>(menus.Title, menus.Style);
    }

    protected override void Update(StepTime time, InputState input)
    {
        view!.IsCalm = IsCalm;
        view.Step(PaintedView.FindLook(input.MousePosition, input.ScreenSize));
        menu!.Step(MenuInput.Read(input));
    }

    protected override void Draw(Frame frame)
    {
        view!.Draw(frame);
        painter!.Draw(frame, menu!);
    }
}
