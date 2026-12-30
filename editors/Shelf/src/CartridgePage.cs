// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Panels;

namespace Shvlchck.Editors.Shelf;

/// <summary>A cartridge with its picture and, for a program, what starts it.</summary>
/// <param name="Cartridge">What the data file says.</param>
/// <param name="Picture">The picture, or null when there is none.</param>
/// <param name="Launcher">Starts the program, or null for a new game.</param>
internal sealed record ShelfCartridge(Cartridge Cartridge, SpriteSheet? Picture, ProgramLauncher? Launcher);

/// <summary>The first page: the cartridges side by side.</summary>
/// <param name="cartridges">The cartridges, from left to right.</param>
internal sealed class CartridgePage(IReadOnlyList<ShelfCartridge> cartridges)
{
    public const float CardWidth = 232f;

    private const float Padding = 8f;

    /// <summary>Every cartridge picture is this wide and high.</summary>
    private const float PictureWidth = 346f;

    private const float PictureHeight = 461f;
    private const float PictureRoom = (CardWidth - (2f * Padding)) * PictureHeight / PictureWidth;

    private const float NameRoom = 28f;
    private const float SentenceRoom = 60f;
    private const float CardHeight = PictureRoom + NameRoom + SentenceRoom + (2f * Padding);

    private static readonly Color PlainColor = new(0.23f, 0.23f, 0.27f);

    public IReadOnlyList<ShelfCartridge> Cartridges => cartridges;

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

    /// <summary>How far from the left the cartridge for a new game stands, in units.</summary>
    public float FindNewGameLeft(ToolScreen screen)
    {
        float spacing = screen.Style.Sizes.Spacing;

        for (int index = 0; index < cartridges.Count; index++)
        {
            if (cartridges[index].Cartridge.Does == CartridgeAction.NewGame)
            {
                return index % FindColumns(screen) * (CardWidth + spacing);
            }
        }

        return 0f;
    }

    private static int FindColumns(ToolScreen screen)
    {
        float spacing = screen.Style.Sizes.Spacing;
        return Math.Max(1, (int)((screen.GetFreeWidth() + spacing) / (CardWidth + spacing)));
    }

    /// <returns>The cartridge that was chosen in this step, or null.</returns>
    public ShelfCartridge? Show(ToolScreen screen, long stepNumber)
    {
        ShelfCartridge? chosen = null;
        int columns = FindColumns(screen);

        for (int index = 0; index < cartridges.Count; index++)
        {
            if (index % columns != 0)
            {
                screen.SameLine();
            }

            ShelfCartridge cartridge = cartridges[index];
            OwnControl control = screen.AddOwnControl(cartridge.Cartridge.Name, CardWidth, CardHeight);
            Paint(screen, cartridge, control);

            if (control.WasClicked)
            {
                chosen = cartridge;
            }
        }

        return chosen;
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

    private static void Paint(ToolScreen screen, ShelfCartridge cartridge, OwnControl control)
    {
        PanelColors colors = screen.Style.Colors;
        Color background = control.IsHeld ? colors.Pressed : control.IsHovered ? colors.Hovered : colors.Background;
        screen.PaintBox(control.Area, background, hasRoundCorners: true);
        ScreenArea inner = control.Area.Shrink(Padding * screen.Scale);

        if (inner.IsEmpty)
        {
            return;
        }

        Vector2 size = new(inner.Width, inner.Width * PictureHeight / PictureWidth);
        Vector2 corner = new(inner.Left, inner.Top);

        if (cartridge.Picture is SpriteSheet picture)
        {
            screen.PaintSprite(new Sprite(picture) { Position = new Vector3(corner + (size / 2f), 0f), Size = size });
        }
        else
        {
            PaintPlain(screen, cartridge.Cartridge.Name, corner, size);
        }

        Vector2 textPlace = corner + new Vector2(0f, size.Y + (Padding * screen.Scale));
        screen.PaintText(cartridge.Cartridge.Name, textPlace);
        screen.PaintText(
            cartridge.Cartridge.Sentence, textPlace + new Vector2(0f, NameRoom * screen.Scale), colors.FaintText, inner.Width);
    }

    /// <summary>A cartridge without a picture, with its name on the label.</summary>
    private static void PaintPlain(ToolScreen screen, string name, Vector2 corner, Vector2 size)
    {
        float margin = size.X * 0.08f;
        screen.PaintBox(
            new ScreenArea(corner.X + margin, corner.Y + margin, size.X - (2f * margin), size.Y - (2f * margin)),
            PlainColor,
            hasRoundCorners: true);
        Vector2 nameSize = screen.MeasureText(name);
        screen.PaintText(name, new Vector2(corner.X + ((size.X - nameSize.X) / 2f), corner.Y + (size.Y / 3f)));
    }
}
