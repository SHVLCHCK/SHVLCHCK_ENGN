// 270101_code
// 270101_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Editors.IMGEDTR;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Panels;
using Shvlchck.PictureLibrary;

namespace Shvlchck.IMGEDTR.Tests;

/// <summary>The whole editor without a window, and the hands of a person who uses it with the mouse and the keyboard.</summary>
internal sealed class TestEditor : IDisposable
{
    private readonly HeadlessGame<ImageEditor> game;

    /// <param name="canDraw">Whether the graphics card is used.</param>
    /// <param name="width">The width of the window.</param>
    /// <param name="height">The height of the window.</param>
    /// <param name="displayScale">How large the system shows everything.</param>
    /// <param name="data">Other data than that of the editor, or null.</param>
    /// <param name="player">The files of a player, or null for a test that must not write outside.</param>
    public TestEditor(
        bool canDraw = false, int width = 1280, int height = 720, float displayScale = 1f, GameData? data = null, PlayerFiles? player = null)
    {
        game = HeadlessGame.Start(
            start => new ImageEditor(start),
            canTakeScreenshots: canDraw,
            screenSize: new ScreenSize(width, height) { DisplayScale = displayScale },
            data: data,
            playerFiles: player);
        Play("wait 1 step");
    }

    public ImageEditor Editor => game.Game;

    public ToolScreen Screen => Editor.Screen;

    public LibraryPage Page => Editor.OpenPage!;

    public string? CopiedText => game.CopiedText;

    public IReadOnlyList<string> OpenedFolders => game.OpenedFolders;

    /// <summary>The names of the pictures whose cards are on the page.</summary>
    public IReadOnlyList<string> Found => [.. Page.Found.Select(picture => picture.Name)];

    public string Report => game.GetState().ToJson();

    public void Play(string script)
    {
        game.Play(script);
    }

    /// <summary>Goes on until every picture is read that is wanted now.</summary>
    public void FinishReading()
    {
        // Each step takes over some pictures and begins to read others, so this ends when all of them are there.
        for (int step = 0; Editor.IsReading; step++)
        {
            Assert.True(step < 1000, "The pictures are never finished.");
            Editor.WaitForPictures();
            Play("wait 1 step");
        }
    }

    public ShownControl Get(string name)
    {
        return Screen.FindControl(name) ?? throw new InvalidOperationException($"There is no control named '{name}'.");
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

    /// <summary>Clicks a control. One that is further down has to be scrolled into sight first, as <see cref="GiveKeyboardTo"/> does.</summary>
    public void Click(string name, float x = 0.5f, float y = 0.5f)
    {
        PointAt(name, x, y);
        Play("press press\nwait 1 step");
    }

    public void GiveKeyboardTo(string name)
    {
        Assert.True(Screen.GiveKeyboardTo(name), $"There is no control named '{name}'.");
        Play("wait 2 steps");
    }

    public void PressKeys(params string[] keys)
    {
        Play(string.Join('\n', keys.Select(key => "press key " + key)) + "\nwait 1 step");
    }

    public void Search(string words)
    {
        Click("search");
        Play($"type \"{words}\"\nwait 1 step");
    }

    public void OpenTab(EditorPage tab)
    {
        GiveKeyboardTo("pages");
        PressKeys("left", "left");
        PressKeys([.. Enumerable.Repeat("right", (int)tab)]);
        Assert.Equal(tab, Editor.Page);
    }

    /// <summary>Chooses a picture with the keyboard, which scrolls to its card.</summary>
    public void Choose(LibraryPicture picture)
    {
        GiveKeyboardTo(picture.Card.Name);
        PressKeys("enter");
    }

    public Image TakeScreenshot()
    {
        return game.TakeScreenshot();
    }

    public void Dispose()
    {
        game.Dispose();
    }
}
