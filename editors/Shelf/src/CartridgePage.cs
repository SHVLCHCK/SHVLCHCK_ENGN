// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.Shelf;

/// <summary>A cartridge with its picture and, for a program, what starts it.</summary>
/// <param name="Cartridge">What the data file says.</param>
/// <param name="Picture">The picture, or null when there is none.</param>
/// <param name="Launcher">Starts the program, or null for a new game.</param>
internal sealed record ShelfCartridge(Cartridge Cartridge, SpriteSheet? Picture, ProgramLauncher? Launcher);

/// <summary>The first page: the cartridges in a wooden case.</summary>
/// <param name="cartridges">The cartridges, from left to right.</param>
/// <param name="look">The sizes and colors of the case.</param>
/// <param name="wood">The pictures of the case.</param>
internal sealed class CartridgePage(IReadOnlyList<ShelfCartridge> cartridges, CaseFile look, WoodPictures wood)
{
    private readonly CasePainter painter = new(look, wood);
    private readonly StandingCartridge[] standing =
        [.. cartridges.Select(cartridge => new StandingCartridge(new SentenceLines(cartridge.Cartridge.Sentence)))];

    public IReadOnlyList<ShelfCartridge> Cartridges => cartridges;

    /// <summary>Gets where everything was in the last step.</summary>
    public CaseLayout Layout { get; private set; }

    /// <summary>Gets the cartridge that was chosen last and has something to report, or null.</summary>
    public ShelfCartridge? Active { get; private set; }

    /// <summary>The state that the message was written for.</summary>
    private LaunchState describedState;

    /// <summary>Gets a sentence about what the shelf does, or an empty text.</summary>
    public string Message { get; private set; } = "";

    /// <summary>Gets what went wrong in full, or an empty text.</summary>
    public string Details { get; private set; } = "";

    public void Step()
    {
        foreach (ShelfCartridge cartridge in cartridges)
        {
            cartridge.Launcher?.Step();
        }

        if (Active?.Launcher is ProgramLauncher launcher && launcher.State != describedState)
        {
            Describe(Active.Cartridge.Name, launcher);
        }
    }

    /// <summary>Does what a click on a program's cartridge does.</summary>
    public void Choose(ShelfCartridge cartridge)
    {
        if (cartridge.Launcher is not ProgramLauncher launcher)
        {
            return;
        }

        Active = cartridge;

        if (!launcher.Start())
        {
            Message = $"{cartridge.Cartridge.Name} is open already or about to open. Look for its window.";
            Details = "";
            return;
        }

        Describe(cartridge.Cartridge.Name, launcher);
    }

    /// <summary>Says whether a cartridge is raised, because the mouse or the keyboard is on it.</summary>
    public bool IsRaised(int cartridge)
    {
        return standing[cartridge].IsRaised;
    }

    /// <summary>Finds where the cartridge for a new game is, or gives -1 when there is none.</summary>
    public int FindNewGame()
    {
        for (int index = 0; index < cartridges.Count; index++)
        {
            if (cartridges[index].Cartridge.Does == CartridgeAction.NewGame)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Paints the case. The cartridges come after it, one row after the other.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="view">What can be seen of the page, in pixels.</param>
    /// <param name="pageTop">Where the page begins, in pixels. That is above the view when it is scrolled.</param>
    public void ShowCase(ToolScreen screen, ScreenArea view, float pageTop)
    {
        Layout = new CaseLayout(look, view.Width / screen.Scale, view.Height / screen.Scale, cartridges.Count);
        painter.Begin(screen, new Vector2(view.Left, pageTop));
        painter.PaintWall(Layout);

        // Whether a cartridge is raised is known from the step before. Nobody can see the difference.
        for (int index = 0; index < cartridges.Count; index++)
        {
            painter.PaintWallShadow(Layout.FindMiddle(index), Layout.FindBoardOf(index), standing[index].IsRaised);
        }

        painter.PaintFrame(Layout);
    }

    /// <summary>Shows the cartridges of one board, at the place where the next control goes.</summary>
    /// <returns>The cartridge that was chosen in this step, or null.</returns>
    public ShelfCartridge? ShowRow(ToolScreen screen, int row)
    {
        ShelfCartridge? chosen = null;
        CasePart press = look.Cartridges.Press;
        int first = row * Layout.Columns;
        int end = Math.Min(cartridges.Count, first + Layout.Columns);

        for (int index = first; index < end; index++)
        {
            if (index == first)
            {
                screen.Indent(Layout.FindMiddle(index) + press.X - screen.Style.Sizes.AreaPadding);
            }
            else
            {
                screen.SameLine();
                screen.Indent(look.Cartridges.Distance - press.Width - screen.Style.Sizes.Spacing);
            }

            ShelfCartridge cartridge = cartridges[index];
            OwnControl control = screen.AddOwnControl(cartridge.Cartridge.Name, press.Width, press.Height);
            standing[index].Update(control);
            painter.PaintCartridge(cartridge, Layout.FindMiddle(index), Layout.FindBoardOf(index), standing[index].IsRaised);

            if (control.WasClicked)
            {
                chosen = cartridge;
            }
        }

        return chosen;
    }

    /// <summary>Paints the sentences of the raised cartridges, over everything else.</summary>
    public void ShowSentences(ToolScreen screen)
    {
        int newGame = FindNewGame();
        float room = look.Sentence.Width - (2f * look.Sentence.Padding);

        for (int index = 0; index < cartridges.Count; index++)
        {
            if (standing[index].IsRaised)
            {
                painter.PaintSentence(
                    standing[index].Sentence.Find(screen, room),
                    Layout.FindMiddle(index),
                    Layout.FindBoardOf(index),
                    isBelowButton: index == newGame);
            }
        }
    }

    /// <summary>Paints the box behind a message.</summary>
    /// <returns>Where it is, in pixels.</returns>
    public ScreenArea PaintMessageBox(float left, float top, float width, float height)
    {
        painter.PaintDarkBox(left, top, width, height);
        return painter.FindArea(left, top, width, height);
    }

    /// <summary>What the line below the cartridges says.</summary>
    public string FindStatus(long stepNumber, int stepsPerSecond)
    {
        if (Active?.Launcher?.State != LaunchState.Building)
        {
            return Message;
        }

        // Dots that come and go show that the program still works.
        int dots = 1 + (int)(stepNumber / (stepsPerSecond / 2) % 3);
        return Message + new string('.', dots);
    }

    private void Describe(string name, ProgramLauncher launcher)
    {
        describedState = launcher.State;
        (Message, Details) = launcher.State switch
        {
            LaunchState.Building => ($"Building {name}. The first time takes about a minute", ""),
            LaunchState.Running => ($"{name} is open.", ""),
            LaunchState.Failed => ($"{name} did not start. Copy the details and ask for help with them.", launcher.Details),
            _ => ("", ""),
        };
    }

    /// <summary>What changes about a cartridge while it stands on its board.</summary>
    private sealed class StandingCartridge(SentenceLines sentence)
    {
        private bool wasPressedWithMouse;

        public SentenceLines Sentence => sentence;

        public bool IsRaised { get; private set; }

        public void Update(in OwnControl control)
        {
            // A click also gives the keyboard to the cartridge, but then it must not stay raised after the mouse left.
            wasPressedWithMouse = control.IsHeld || (wasPressedWithMouse && control.HasFocus);
            IsRaised = control.IsHovered || (control.HasFocus && !wasPressedWithMouse);
        }
    }
}
