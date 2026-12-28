// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.CallASpade;
using Shvlchck.Games.CallASpade.Drawing;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Graphics;

namespace Shvlchck.CallASpade.Tests.Drawing;

/// <summary>Plays the first game and looks where its sentences are.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class LessonPlaceTests
{
    private static readonly ScreenSize Usual = new(1280, 720);
    private static readonly HudPanel News = TestFiles.Game.Hud.News;

    /// <summary>Every sentence of the lesson could come with any news, so all of them are measured in every turn.</summary>
    [Fact]
    public void ARuleNeverCoversACardOrTheTray()
    {
        using HeadlessGame<MeasuredGame> game = Start();
        MatchSetup first = new(Opponent: 0, Cards: 0, Lender: null, IsEvening: true, IsLesson: true);
        Duel duel = DuelDesk.Deal(TestFiles.Game, first, seed: 1, Side.Near);
        DuelDesk desk = new(TestFiles.Game, first, duel, new OpponentChoice(false, ComputerLevel.Normal, 1), ["The baker played: hammer", "The baker played: honey cake in hole 4"]);
        float highest = GetSentences(TestFiles.Game.Lesson.Sentences).Min(sentence => game.Game.Painter.FindTopOfLesson(desk, sentence));

        TableLayout layout = desk.Layout;
        CardShape card = TestFiles.Game.Table.Card;
        Vector2 deck = Find(layout, layout.GetDeckPlace() + new Vector3(0f, 0f, card.Height / 2f));
        Vector2 hand = Find(layout, layout.GetHandPose(Side.Near, 3, 4).Position + new Vector3(card.Width / 2f, 0f, 0f));
        Vector2 lastNumbers = Find(layout, layout.GetHoleCenter(Duel.HoleCount - 1) with { Z = TestFiles.Game.Table.Holes.NumbersZ });

        Assert.True(highest > deck.Y, $"The rule begins at {highest}, and the deck ends at {deck.Y}.");
        Assert.True(News.X > hand.X, $"The rule begins at {News.X}, and the hand ends at {hand.X}.");
        Assert.True(News.X >= lastNumbers.X + (TestFiles.Game.Hud.Preview.Width / 2f), "The rule covers what a card does in the last hole.");
    }

    [Fact]
    public void ALineOfAGuestStaysAboveTheirCardsAndBesideTheirHead()
    {
        using HeadlessGame<MeasuredGame> game = Start();
        TableLayout layout = new DuelDesk(
            TestFiles.Game, new MatchSetup(0, 0, Lender: null, IsEvening: false, IsLesson: false),
            DuelDesk.Deal(TestFiles.Game, new MatchSetup(0, 0, Lender: null, IsEvening: false, IsLesson: false), seed: 1, Side.Near),
            new OpponentChoice(false, ComputerLevel.Normal, 1), []).Layout;
        LinesFile style = TestFiles.Game.Lines;
        float topOfCards = Find(layout, layout.GetHandPose(Side.Far, 0, 4).Position).Y - 60f;

        foreach ((string name, GuestLines guest) in style.Guests)
        {
            Vector2 corner = Find(layout, RoomPicture.FindPlace(TestFiles.Game, layout.Camera, new Vector2(guest.X, guest.Y)));
            float tallest = guest.ListAll().SelectMany(entry => entry.Lines).Max(line => game.Game.Painter.MeasureSpeech(style, line).Y);

            Assert.True(corner.Y >= 0f && corner.Y + tallest <= topOfCards, $"{name}: from {corner.Y} to {corner.Y + tallest}, cards from {topOfCards}.");
            Assert.True(corner.X >= 680f && corner.X + style.Width <= 1000f, $"{name}: from {corner.X}.");
        }
    }

    private static IEnumerable<string> GetSentences(LessonSentences sentences)
    {
        return typeof(LessonSentences).GetProperties()
            .Where(property => property.PropertyType == typeof(string))
            .Select(property => (string)property.GetValue(sentences)!);
    }

    private static Vector2 Find(TableLayout layout, Vector3 place)
    {
        return layout.Camera.WorldToScreen(place, Usual) ?? throw new InvalidOperationException("The place is behind the camera.");
    }

    private static HeadlessGame<MeasuredGame> Start()
    {
        Assert.SkipWhen(OperatingSystem.IsMacOS(), "macOS allows this only on the thread that started the program.");

        try
        {
            return HeadlessGame.Start(start => new MeasuredGame(start), canTakeScreenshots: true, data: GameData.OpenFolder(TestFiles.GameFolder));
        }
        catch (ShvlchckException exception) when (exception.Code == "SHV2001")
        {
            Assert.Skip(exception.Message);
            throw;
        }
    }

    /// <summary>A game that only loads the font.</summary>
    private sealed class MeasuredGame(GameStart start) : Game
    {
        private readonly GameData data = start.Data;

        public HudPainter Painter { get; private set; } = null!;

        protected override void Load(GameDevices devices)
        {
            HudFile hud = TestFiles.Game.Hud;
            SpriteSheet white = new(devices.Graphics.CreateTexture(new Image(1, 1)), pixelsPerUnit: 1f);
            Painter = new HudPainter(hud, white, Font.Load(data, hud.Font, devices.Graphics));
        }

        protected override void Update(StepTime time, InputState input)
        {
        }

        protected override void Draw(Frame frame)
        {
        }
    }
}
