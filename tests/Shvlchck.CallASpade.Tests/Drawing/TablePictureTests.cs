// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Drawing;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Moving;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Games.CallASpade.Showing;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.CallASpade.Tests.Drawing;

/// <summary>Draws the real table with a card that a test puts somewhere.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class TablePictureTests
{
    /// <summary>A move of a tenth of a pixel, in units of the table. The hand has about 56 pixels for each unit.</summary>
    private const float SmallMove = 0.0018f;

    /// <summary>A pixel art card that lies in the hand.</summary>
    private static readonly Pose InHand = new(new Vector3(0f, 0.6f, 3.4f), Quaternion.Identity, Scale: 1f);

    /// <summary>The same card far away and tilted, where a pixel of the art is smaller than one of the window.</summary>
    private static readonly Pose SmallAndTilted = new(
        new Vector3(0f, 0.8f, 0f), Quaternion.CreateFromAxisAngle(Vector3.Normalize(new Vector3(1f, 0f, 0.5f)), 0.7f), Scale: 0.3f);

    [Fact]
    public void ASlowCardChangesOnlyALittleFromPictureToPicture()
    {
        int copies = TestFiles.Game.Look.Cards.SmallerCopies;
        float inHand = MeasureLargestChange(InHand, copies);
        float small = MeasureLargestChange(SmallAndTilted, copies);
        float smallWithoutCopies = MeasureLargestChange(SmallAndTilted, smallerCopies: 0);

        TestContext.Current.TestOutputHelper?.WriteLine($"In the hand {inHand}, small {small}, small without copies {smallWithoutCopies}.");
        Assert.InRange(inHand, 0f, 0.02f);
        Assert.InRange(small, 0f, 0.02f);
        Assert.True(small < 0.7f * smallWithoutCopies, $"With smaller copies it changes by {small}, and without them by {smallWithoutCopies}.");
    }

    [Fact]
    public void DrawingMakesNoGarbage()
    {
        using HeadlessGame<CardStage> game = StartStage(TestFiles.Game);
        game.Game.IsGarbageChecked = true;

        game.TakeScreenshot();
    }

    /// <summary>Moves a card in tiny steps and finds how much a pixel of the card changes at most from one picture to the next.</summary>
    private static float MeasureLargestChange(Pose pose, int smallerCopies)
    {
        LookFile look = TestFiles.Game.Look;
        GameFiles files = TestFiles.Game with { Look = look with { Cards = look.Cards with { SmallerCopies = smallerCopies } } };
        using HeadlessGame<CardStage> game = StartStage(files);
        game.Game.CardPose = pose;
        Image before = game.TakeScreenshot();
        PixelArea area = FindCard(game.Game.Desk.Layout.Camera, pose, before);
        float largest = 0f;

        for (int step = 1; step <= 12; step++)
        {
            game.Game.CardPose = pose with { Position = pose.Position + new Vector3(step * SmallMove, 0f, 0f) };
            Image after = game.TakeScreenshot();
            largest = MathF.Max(largest, MeasureChange(before, after, area));
            before = after;
        }

        return largest;
    }

    private static PixelArea FindCard(Camera camera, Pose pose, Image picture)
    {
        ScreenSize screen = new(picture.Width, picture.Height);
        Vector2 middle = camera.WorldToScreen(pose.Position, screen)!.Value;
        // A square that stays inside the card.
        float radius = 0.56f * Vector2.Distance(middle, camera.WorldToScreen(pose.FindPlace(new Vector3(0f, 0f, 1.4f)), screen)!.Value);
        return new PixelArea((int)(middle.X - radius), (int)(middle.Y - radius), (int)(2f * radius));
    }

    /// <summary>Gives the average change of a color part, where 1 is from black to white.</summary>
    private static float MeasureChange(Image before, Image after, PixelArea area)
    {
        float sum = 0f;

        for (int y = area.Top; y < area.Top + area.Size; y++)
        {
            for (int x = area.Left; x < area.Left + area.Size; x++)
            {
                Color first = before.GetPixel(x, y);
                Color second = after.GetPixel(x, y);
                sum += MathF.Abs(first.Red - second.Red) + MathF.Abs(first.Green - second.Green) + MathF.Abs(first.Blue - second.Blue);
            }
        }

        return sum / (3f * area.Size * area.Size);
    }

    private static HeadlessGame<CardStage> StartStage(GameFiles files)
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            return HeadlessGame.Start(
                start => new CardStage(start, files), canTakeScreenshots: true, data: GameData.OpenFolder(TestFiles.GameFolder));
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
            throw;
        }
    }

    private readonly record struct PixelArea(int Left, int Top, int Size);

    /// <summary>Shows a table on which the pixel art card falls, and stays wherever a test puts it.</summary>
    private sealed class CardStage : Game
    {
        private readonly GameFiles files;
        private readonly GameData data;
        private readonly TableMovement movement;
        private readonly MovingCard card;
        private TablePicture? table;

        public CardStage(GameStart start, GameFiles files)
        {
            this.files = files;
            data = start.Data;
            MatchSetup match = new(Opponent: 0, Cards: 0, Lender: null, IsEvening: false, IsLesson: false);
            Duel duel = DuelDesk.Deal(files, match, seed: 1, Side.Near);
            Desk = new DuelDesk(files, match, duel, new OpponentChoice(false, default, 1), []);
            movement = new TableMovement(files, stepsPerSecond: 120, Desk, isDealt: false);
            int number = Enumerable.Range(0, duel.Setup.Cards.Count).First(index => duel.Setup.Cards[index] == new Card(CardKind.Digging, 4, Tool.Shovel));
            card = new MovingCard(number, new SmoothedPose(InHand, stepsPerSecond: 120));
            movement.GetHand(Side.Near).Cards.Clear();
            movement.GetHand(Side.Near).Cards.Add(card);
        }

        public DuelDesk Desk { get; }

        public bool IsGarbageChecked { get; set; }

        public Pose CardPose
        {
            set => card.Pose.JumpTo(value);
        }

        protected override void Load(GameDevices devices)
        {
            table = new TablePicture(files, devices.Graphics, GamePictures.Load(data, files));
        }

        protected override void Update(StepTime time, InputState input)
        {
        }

        protected override void Draw(Frame frame)
        {
            if (IsGarbageChecked)
            {
                GarbageCheck.AssertMakesNone(() => table!.Draw(frame, Desk, movement, blend: 0.5f));
            }
            else
            {
                table!.Draw(frame, Desk, movement, blend: 0.5f);
            }
        }
    }
}
