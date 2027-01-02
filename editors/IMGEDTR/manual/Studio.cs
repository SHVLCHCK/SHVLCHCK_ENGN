// 270101_code
// 270101_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;

namespace Shvlchck.Editors.IMGEDTR.Manual;

/// <summary>The editor without a window, for a new person who has saved nothing yet, with a hand that uses it and a camera.</summary>
internal sealed class Studio : IDisposable
{
    /// <summary>The size of the window when somebody starts the editor.</summary>
    private static readonly ScreenSize WindowSize = new(1280, 720);

    private readonly string playerFolder = Directory.CreateTempSubdirectory("imgedtr-manual-").FullName;
    private readonly HeadlessGame<ImageEditor> editor;

    /// <param name="data">Other data than that of the editor, or null.</param>
    public Studio(GameData? data = null)
    {
        // An exported editor does not know the engine's folder, so no picture shows where that is on this computer.
        editor = HeadlessGame.Start(
            start => new ImageEditor(start), canTakeScreenshots: true, screenSize: WindowSize, data: data,
            playerFiles: PlayerFiles.InFolder(playerFolder), isExported: true);
        Play("wait 2 steps");
    }

    public ImageEditor Editor => editor.Game;

    public void Dispose()
    {
        editor.Dispose();
        Directory.Delete(playerFolder, recursive: true);
    }

    public void Play(string script)
    {
        editor.Play(script);
        FinishReading();
    }

    /// <summary>Chooses a picture of the library by its name.</summary>
    public void Choose(string name)
    {
        LibraryPicture picture = Editor.Library.FindByName(name) ?? throw new InvalidOperationException($"The library has no picture '{name}'.");
        Press(picture.Card.Name);
    }

    /// <summary>Scrolls to a control and presses it.</summary>
    public void Press(string name)
    {
        GiveKeyboardTo(name);
        Play("press key enter\nwait 2 steps");
    }

    /// <summary>Writes into a field.</summary>
    public void Write(string field, string text)
    {
        GiveKeyboardTo(field);
        Play($"press key a with control\ntype \"{text}\"\npress key enter\nwait 2 steps");
    }

    /// <summary>Goes to a line of a list.</summary>
    public void PickLine(string list, int line)
    {
        GiveKeyboardTo(list);
        Play(string.Join('\n', Enumerable.Repeat("press key down", line).Prepend("press key home")) + "\nwait 2 steps");
    }

    /// <summary>Scrolls a control into sight.</summary>
    public void GiveKeyboardTo(string name)
    {
        if (!Editor.Screen.GiveKeyboardTo(name))
        {
            throw new InvalidOperationException($"There is no control named '{name}'.");
        }

        Play("wait 2 steps");
    }

    /// <summary>Holds the button and moves over places.</summary>
    public void Drag(IEnumerable<Vector2> places)
    {
        Play(string.Join('\n', places.Select(place =>
            string.Create(CultureInfo.InvariantCulture, $"move mouse to {place.X:0.#} {place.Y:0.#}\nhold press for 2 steps"))) + "\nwait 2 steps");
    }

    /// <summary>Takes a picture of the window, on which each control has a number.</summary>
    /// <param name="names">The controls, in the order of their numbers. They all have to be seen at the same time.</param>
    public Sheet LookAt(params string[] names)
    {
        // A click away from everything takes the frame of the keyboard away.
        Play("move mouse to 640 14\npress press\nwait 20 steps");
        ScreenArea[] areas = [.. names.Select(Find)];
        editor.TakeScreenshot();
        Sheet sheet = new(Pixels.From(editor.TakeScreenshot()));

        foreach (ScreenArea area in areas)
        {
            sheet.Mark(area);
        }

        return sheet;
    }

    /// <summary>Finds where a control is on the screen.</summary>
    public ScreenArea Find(string name)
    {
        const float Most = 0.6f;
        ShownControl control = Editor.Screen.FindControl(name) ?? throw new InvalidOperationException($"There is no control named '{name}'.");

        if (control.Visible.Height < control.Area.Height * Most)
        {
            throw new InvalidOperationException($"'{name}' is not in sight.");
        }

        return control.Visible;
    }

    private void FinishReading()
    {
        const int MostSteps = 1000;

        // Each step takes over some pictures and begins to read others, so this ends when all of them are there.
        for (int step = 0; step < MostSteps && Editor.IsReading; step++)
        {
            Editor.WaitForPictures();
            editor.Play("wait 1 step");
        }
    }
}
