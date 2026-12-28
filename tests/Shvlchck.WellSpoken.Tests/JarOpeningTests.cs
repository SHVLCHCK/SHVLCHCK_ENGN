// 261228_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.WellSpoken;
using Shvlchck.Games.WellSpoken.Files;
using Shvlchck.Games.WellSpoken.Reading;
using Shvlchck.Scenes;

namespace Shvlchck.WellSpoken.Tests;

/// <summary>Tests opening a jar by hand: with the mouse, with one button, by itself, and what the story does meanwhile.</summary>
public sealed class JarOpeningTests
{
    private const int StepsPerSecond = 60;
    private const string Jar = "first beekeeper";
    private static readonly GameFiles Files = TestFiles.Game;

    /// <summary>A usual window, an old one, a very wide one and a phone. The game is pixel art, so its pixels are always whole ones.</summary>
    public static TheoryData<int, int> Windows => new() { { 1280, 720 }, { 1024, 768 }, { 3440, 1440 }, { 1080, 1920 } };

    [Fact]
    public void HoldingTheButtonLoosensTheWaxUntilItComesOff()
    {
        JarOpening opening = Create();
        int steps = 1;
        Assert.False(opening.Step(Hold(isPressed: true), isReadingBySelf: false));

        while (!opening.Step(Hold(isPressed: false), isReadingBySelf: false))
        {
            steps++;
            Assert.InRange(opening.Loose, 0.01f, 1f);
        }

        Assert.Equal(Files.Jars.Opening.SecondsToHold * StepsPerSecond, steps, tolerance: 2f);
    }

    [Fact]
    public void AButtonThatIsStillDownFromBeforeOpensNothing()
    {
        JarOpening opening = Create();

        for (int step = 0; step < 300; step++)
        {
            Assert.False(opening.Step(Hold(isPressed: false), isReadingBySelf: false));
        }

        Assert.Equal(0f, opening.Loose);
    }

    [Fact]
    public void PressingTwiceOpensTheJarToo()
    {
        JarOpening opening = Create();

        Assert.False(opening.Step(Hold(isPressed: true), isReadingBySelf: false));
        Assert.False(opening.Step(default, isReadingBySelf: false));
        Assert.True(opening.Step(Hold(isPressed: true), isReadingBySelf: false));
    }

    [Theory]
    [MemberData(nameof(Windows))]
    public void TheWaxIsPulledOffWithTheMouseInEveryWindow(int width, int height)
    {
        ScreenSize screen = new(width, height) { ArtPixelsPerUnit = 1 };
        Vector2 wax = FindWax(screen);
        Vector2 beside = wax + new Vector2(width / 4f, 0f);
        JarOpening opening = Create();

        Assert.False(opening.Step(Mouse(wax, screen, isPressed: true, isDown: true), isReadingBySelf: false));
        Assert.False(opening.Step(Mouse(beside, screen, isPressed: false, isDown: true), isReadingBySelf: false));
        Assert.True(opening.IsPointed);
        Assert.True(opening.Movement.Shift.X > 50f);
        Assert.True(opening.Step(Mouse(beside, screen, isPressed: false, isDown: false), isReadingBySelf: false));
    }

    [Fact]
    public void WaxThatIsLetGoOnTheJarStaysThere()
    {
        ScreenSize screen = new(1280, 720) { ArtPixelsPerUnit = 1 };
        Vector2 wax = FindWax(screen);
        JarOpening opening = Create();

        opening.Step(Mouse(wax, screen, isPressed: true, isDown: true), isReadingBySelf: false);
        opening.Step(Mouse(wax + new Vector2(200f, 0f), screen, isPressed: false, isDown: true), isReadingBySelf: false);
        opening.Step(Mouse(wax + new Vector2(5f, 0f), screen, isPressed: false, isDown: true), isReadingBySelf: false);

        Assert.False(opening.Step(Mouse(wax + new Vector2(5f, 0f), screen, isPressed: false, isDown: false), isReadingBySelf: false));
        opening.Step(Mouse(Vector2.Zero, screen, isPressed: false, isDown: false), isReadingBySelf: false);
        Assert.Equal(Vector2.Zero, opening.Movement.Shift);
    }

    [Fact]
    public void AClickOnTheWaxAndOneBesideTheJarOpenIt()
    {
        ScreenSize screen = new(1280, 720) { ArtPixelsPerUnit = 1 };
        Vector2 wax = FindWax(screen);
        Vector2 beside = wax + new Vector2(300f, 0f);
        JarOpening opening = Create();

        Assert.False(opening.Step(Mouse(wax, screen, isPressed: true, isDown: true), isReadingBySelf: false));
        Assert.False(opening.Step(Mouse(wax, screen, isPressed: false, isDown: false), isReadingBySelf: false));
        Assert.False(opening.Step(Mouse(beside, screen, isPressed: false, isDown: false), isReadingBySelf: false));
        bool isOpen = opening.Step(Mouse(beside, screen, isPressed: true, isDown: true), isReadingBySelf: false);
        isOpen |= opening.Step(Mouse(beside, screen, isPressed: false, isDown: false), isReadingBySelf: false);

        Assert.True(isOpen);
    }

    [Fact]
    public void TheJarOpensByItselfWhileTheStoryGoesOnByItself()
    {
        JarOpening opening = Create();
        int steps = 0;

        while (!opening.Step(default, isReadingBySelf: true))
        {
            steps++;
        }

        Assert.Equal(Files.Jars.Opening.SecondsBySelf * StepsPerSecond, steps, tolerance: 2f);
    }

    [Fact]
    public void TheStoryWaitsForThePlayerAndTheFirstJarBreaksByAccident()
    {
        using HeadlessGame<WellSpokenGame> game = GameSteps.StartReading();
        SceneReader reader = ReadToAJar(game);
        Assert.Equal(Jar, FindOpening(reader)!.Jar);
        Assert.False(reader.IsBoxVisible);

        game.Play("wait 300 steps");
        Assert.Equal(Jar, FindOpening(reader)!.Jar);
        Assert.False(WellSpokenDirection.IsOpen(reader.Stage, Jar));

        game.Play("hold go-on for 60 steps");
        Assert.Null(FindOpening(reader));
        Assert.True(WellSpokenDirection.IsOpen(reader.Stage, Jar));
        Assert.Contains(game.PlayedSounds, sound => sound.File.Contains("jar-cracks", StringComparison.Ordinal));
        // The tune of the seal has its time before the jar speaks.
        game.Play("wait 240 steps");
        Assert.True(reader.IsBoxVisible);
    }

    /// <summary>The first jar that is opened by hand is a moment that nobody should miss, only because they had to stop there.</summary>
    [Fact]
    public void AJarStillWaitsAfterTheGameWasClosedInFrontOfIt()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<WellSpokenGame> first = GameSteps.StartReading(files))
        {
            ReadToAJar(first);
        }

        using HeadlessGame<WellSpokenGame> second = GameSteps.StartReading(files);
        SceneReader reader = second.GetReader();
        Assert.Equal(Jar, FindOpening(reader)!.Jar);
        Assert.False(reader.WasLineRead);
        Assert.False(WellSpokenDirection.IsOpen(reader.Stage, Jar));

        second.Play("hold go-on for 60 steps");
        Assert.Null(FindOpening(reader));

        // Now it is open, also when the game is closed before the jar begins to speak.
        using HeadlessGame<WellSpokenGame> third = GameSteps.StartReading(files);
        Assert.Null(FindOpening(third.GetReader()));
        Assert.True(WellSpokenDirection.IsOpen(third.GetReader().Stage, Jar));
    }

    /// <summary>Whoever begins anew has read the line with the jar before, so skipping must not wait there for the player.</summary>
    [Fact]
    public void SkippingDoesNotStopAtAJar()
    {
        PlayerFiles files = PlayerFiles.InMemory();

        using (HeadlessGame<WellSpokenGame> first = GameSteps.StartReading(files))
        {
            ReadToAJar(first);

            // The line counts as read when the jar begins to speak, which is after the tune of the seal.
            first.Play("press go-on\nwait 1 step\npress go-on\nwait 240 steps");
            Assert.True(WellSpokenDirection.IsOpen(first.GetReader().Stage, Jar));
            Assert.True(first.GetReader().IsBoxVisible);
        }

        using HeadlessGame<WellSpokenGame> second = GameSteps.Start(files);
        second.Play("press menu-down\npress menu-select\npress skip");
        SceneReader reader = second.GetReader();
        Assert.True(reader.IsSkipping);

        for (int step = 0; step < 3000 && !WellSpokenDirection.IsOpen(reader.Stage, Jar); step++)
        {
            Assert.Null(FindOpening(reader));
            second.Play(reader.IsSkipping ? "wait 1 step" : "press go-on\nwait 5 steps\npress skip");
        }

        Assert.True(WellSpokenDirection.IsOpen(reader.Stage, Jar));
    }

    private static JarOpening Create()
    {
        return new JarOpening(Files, Jar, Files.Stage.Spots.Middle, StepsPerSecond);
    }

    /// <summary>Reads until a jar has to be opened by hand.</summary>
    private static SceneReader ReadToAJar(HeadlessGame<WellSpokenGame> game)
    {
        SceneReader reader = game.GetReader();

        for (int press = 0; press < 1000 && FindOpening(reader) is null; press++)
        {
            game.Play(reader.Box.Choices.Count > 0 ? "wait 20 steps\npress go-on" : "press go-on");
        }

        Assert.NotNull(FindOpening(reader));
        return reader;
    }

    private static JarOpening? FindOpening(SceneReader reader)
    {
        return (reader.Task as HeardJarOpening)?.Opening;
    }

    private static SceneInput Hold(bool isPressed)
    {
        return new SceneInput(new ConversationInput(isPressed, false, false)) { IsGoOnDown = true };
    }

    private static SceneInput Mouse(Vector2 place, ScreenSize screen, bool isPressed, bool isDown)
    {
        ConversationInput words = new(false, false, false)
        {
            IsClickPressed = isPressed,
            HasMouseMoved = true,
            Pointer = place,
            ScreenSize = screen,
        };
        return new SceneInput(words) { IsClickDown = isDown };
    }

    /// <summary>Finds the wax in the window. The pixels of the art are drawn as a whole number of pixels of the window.</summary>
    private static Vector2 FindWax(ScreenSize screen)
    {
        PaintedJar jar = Files.Scenery.Jars[Jar];
        int scale = Math.Max(1, (int)Math.Min(screen.Width / Files.Stage.WidthInPixels, screen.Height / Files.Stage.HeightInPixels));
        return new Vector2(screen.Width / 2f, screen.Height - ((jar.OpeningY + 15f) * scale));
    }
}
