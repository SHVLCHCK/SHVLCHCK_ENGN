// 261229_code
// 261228_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Cli.Tests;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Panels.Tests;

/// <summary>A program whose controls a test describes, and the hands of a player who uses it.</summary>
internal sealed class TestTool : IDisposable
{
    private const string StyleFile = """
        {
          "formatVersion": 1,
          "fonts": { "normal": "roboto-regular.ttf", "bold": "roboto-bold.ttf" },
          "sizes": {
            "textHeight": 18, "headingHeight": 23, "controlHeight": 30, "controlPadding": 12, "spacing": 8, "areaPadding": 14,
            "cornerRadius": 4, "lineWidth": 1, "focusWidth": 2, "borderWidth": 8, "scrollBarWidth": 12, "namePart": 0.36,
            "numberWidth": 64, "questionWidth": 440
          },
          "colors": {
            "background": "#101010", "popup": "#202020", "shade": "#00000080", "line": "#606060", "text": "#ffffff",
            "faintText": "#a0a0a0", "button": "#303030", "field": "#181818", "hovered": "#404040", "pressed": "#505050",
            "on": "#ff8000", "onText": "#000000", "focus": "#0080ff", "marked": "#ff800060", "disabledStrength": 0.4
          }
        }
        """;

    private readonly TemporaryFolder folder = new();
    private readonly GameData data;
    private readonly HeadlessGame<Program> game;

    /// <param name="describe">Describes the controls. It runs in every step.</param>
    /// <param name="width">The width of the window.</param>
    /// <param name="height">The height of the window.</param>
    /// <param name="displayScale">How large the system shows everything.</param>
    /// <param name="canDraw">Whether the graphics card is used.</param>
    public TestTool(Action<ToolScreen> describe, int width = 800, int height = 600, float displayScale = 1f, bool canDraw = false)
    {
        File.WriteAllText(folder.PathTo("game.json"), """
            { "formatVersion": 1, "id": "test-tool", "title": "Test", "publisher": "Shovelchick", "version": "0.1.0",
              "window": { "width": 800, "height": 600 }, "stepsPerSecond": 60 }
            """);
        File.WriteAllText(folder.PathTo("input.json"), """{ "formatVersion": 1, "actions": { "press": ["mouseLeft"] } }""");
        File.WriteAllText(folder.PathTo("panels.json"), StyleFile);

        foreach (string name in new[] { "roboto-regular.ttf", "roboto-bold.ttf" })
        {
            File.Copy(Path.Combine(AppContext.BaseDirectory, "fonts", name), folder.PathTo(name));
        }

        data = GameData.OpenFolder(folder.FullPath);
        game = HeadlessGame.Start(
            start => new Program(start, describe),
            canTakeScreenshots: canDraw,
            screenSize: new ScreenSize(width, height) { DisplayScale = displayScale },
            data: data);
        Play("wait 1 step");
    }

    public ToolScreen Screen => game.Game.Screen;

    public GraphicsDevice Graphics => game.Game.Graphics;

    /// <summary>What the program copied last.</summary>
    public string? CopiedText => game.CopiedText;

    /// <summary>The name of the control that the keyboard steers.</summary>
    public string? Keyboard => Find(control => Screen.HasKeyboard(control));

    /// <summary>Everything that the tool says about itself.</summary>
    public string Report => game.GetState().ToJson();

    public void Play(string script)
    {
        game.Play(script);
    }

    public void PressKeys(params string[] keys)
    {
        Play(string.Join('\n', keys.Select(key => "press key " + key)));
    }

    public ShownControl Get(string name)
    {
        return Screen.FindControl(name) ?? throw new InvalidOperationException($"There is no control named '{name}'.");
    }

    /// <summary>Clicks into the middle of a control, or at another part of its width and height.</summary>
    public void Click(string name, float x = 0.5f, float y = 0.5f)
    {
        PointAt(name, x, y);
        Play("press press");
    }

    public void PointAt(string name, float x = 0.5f, float y = 0.5f)
    {
        ScreenArea area = Get(name).Area;
        MoveTo(new Vector2(area.Left + (area.Width * x), area.Top + (area.Height * y)));
    }

    public void MoveTo(Vector2 place)
    {
        Play(string.Create(CultureInfo.InvariantCulture, $"move mouse to {place.X:0.###} {place.Y:0.###}\nwait 1 step"));
    }

    /// <summary>Holds the mouse button at one place and lets go at another one.</summary>
    public void Drag(Vector2 from, Vector2 to)
    {
        MoveTo(from);
        Play(string.Create(
            CultureInfo.InvariantCulture,
            $"hold press for 2 steps\nmove mouse to {(from.X + to.X) / 2f:0.###} {(from.Y + to.Y) / 2f:0.###}\nhold press for 2 steps\n"
                + $"move mouse to {to.X:0.###} {to.Y:0.###}\nhold press for 2 steps\nwait 1 step"));
    }

    /// <summary>Runs steps in which the player does nothing, without anything around them that could make garbage.</summary>
    public void RunStillSteps(int count)
    {
        game.Game.RunStillSteps(count);
    }

    /// <summary>Lets the screen draw, and fails when that makes garbage.</summary>
    public void CheckThatDrawingMakesNoGarbage()
    {
        game.Game.IsGarbageChecked = true;
        game.TakeScreenshot();
    }

    public Image TakeScreenshot()
    {
        return game.TakeScreenshot();
    }

    public void Dispose()
    {
        game.Dispose();
        data.Dispose();
        folder.Dispose();
    }

    private string? Find(Predicate<ShownControl> isWanted)
    {
        foreach (ShownControl control in Screen.Controls)
        {
            if (isWanted(control))
            {
                return control.Name;
            }
        }

        return null;
    }

    private sealed class Program(GameStart start, Action<ToolScreen> describe) : Game
    {
        private GameWindow? window;
        private InputState? lastInput;
        private long nextStep;
        private ToolScreen? screen;

        public ToolScreen Screen => screen!;

        public GraphicsDevice Graphics { get; private set; } = null!;

        public bool IsGarbageChecked { get; set; }

        public void RunStillSteps(int count)
        {
            for (int step = 0; step < count; step++)
            {
                Describe(new StepTime(nextStep, 60), lastInput!);
            }
        }

        protected override void Load(GameDevices devices)
        {
            window = devices.Window;
            Graphics = devices.Graphics;
            screen = new ToolScreen(start.Data.Read(PanelStyle.FileName, PanelStyle.Format), start.Data, devices.Graphics);
        }

        protected override void Update(StepTime time, InputState input)
        {
            lastInput = input;
            Describe(time, input);
            window!.Typing = Screen.Typing;

            if (Screen.CopiedText is string copied)
            {
                window.CopyText(copied);
            }
        }

        protected override void Draw(Frame frame)
        {
            frame.Clear(new Color(0f, 0f, 0f));

            if (IsGarbageChecked)
            {
                GarbageCheck.AssertMakesNone(() => Screen.Draw(frame));
            }
            else
            {
                Screen.Draw(frame);
            }
        }

        protected override void ReportState(GameState state)
        {
            Screen.ReportState(state);
        }

        private void Describe(StepTime time, InputState input)
        {
            nextStep = time.StepNumber + 1;
            Screen.Begin(time, input);
            describe(Screen);
            Screen.End();
        }
    }
}
