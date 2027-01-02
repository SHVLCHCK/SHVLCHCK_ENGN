// 270102_code
// 270102_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.CardFaces;
using Shvlchck.CardMatches;
using Shvlchck.CardMatchViews;
using Shvlchck.CardOpponents;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Two computer players play the card game of the garden, and one can follow every step of it. A key ends the showing.</summary>
internal sealed class GardenShow : Game, IMatchTable
{
    private const int CardLayer = 10;
    private const int RaisedLayer = 20;
    private const int EffectLayer = 30;

    private readonly GameStart start;
    private readonly int stepsPerSecond;
    private readonly GardenTableFile table;
    private readonly CardMatch match;
    private readonly CardOpponent player;
    private readonly MatchView[] views;
    private readonly Camera camera = new() { ViewHeight = 13.4f };
    private readonly Dictionary<string, CardFace> fronts = [];

    private CardPainter? faces;
    private CardFace? back;
    private CardMovement? movement;
    private MatchShow? show;

    public GardenShow(GameStart start)
    {
        this.start = start;
        stepsPerSecond = start.Data.ReadGameFile().StepsPerSecond;
        table = start.Data.Read("garden-table.json", GardenTableFile.Format);

        CardRulesFile rules = CardRulesFile.Load(start.Data, "card-rules.json");
        CardCatalog catalog = CardCatalog.Load(start.Data, rules, "garden-cards.json");
        IReadOnlyList<string> deck = CardDecksFile.Load(start.Data, catalog, "card-decks.json").Decks["busy-garden"].ListCards();
        match = new CardMatch(catalog, new MatchStart { Deck = deck, OtherDeck = deck, Seed = 3 });
        player = new CardOpponent(catalog, CardOpponentFile.Load(start.Data, catalog, "card-opponent.json"));
        views = [match.CreateView(side: 0), match.CreateView(side: 1)];
    }

    /// <summary>Gets what shows the match, for the tests.</summary>
    public MatchShow Show => show!;

    public Vector3 FindPlayer(int side)
    {
        return FindSpread("life", side).GetPose(0, 1, table.Size).Position;
    }

    public Vector3 FindShard(int side, int index)
    {
        return FindPile(views[0].Places.GetShards(side));
    }

    public Vector3 FindPile(int place)
    {
        return CreateSpreads()[place].GetPose(0, 1, table.Size).Position;
    }

    public Vector3 FindMiddle()
    {
        return Vector3.Zero;
    }

    public string? GetGrade(PrintedCard card)
    {
        return null;
    }

    public void DrawCard(Frame frame, MatchCard card, Pose pose)
    {
        PrintedCard printed = card.Printed;

        if (!fronts.TryGetValue(printed.Name, out CardFace? front))
        {
            bool fights = printed.KindRules.Fights ?? false;
            front = faces!.Create("front", new CardFaceContent(printed.Title)
            {
                Group = printed.Group ?? "none",
                Attack = fights ? printed.Attack : null,
                Health = fights ? printed.Health : null,
            });
            fronts[printed.Name] = front;
        }

        faces!.Draw(frame, front, new CardFaceNow(pose, table.Size.Width)
        {
            Layer = CardLayer,
            Health = card.Damage > 0 ? new CardNumber(card.HealthLeft, CardNumberState.Damaged) : null,
        });
    }

    protected override void Load(GameDevices devices)
    {
        faces = CardPainter.Load(start.Data, "garden-faces.json", devices.Graphics);
        faces.IsTableUpright = true;
        back = faces.Create("back", new CardFaceContent("") { Group = "none" });

        MatchEffects effects = MatchEffects.Load(start.Data, match.Catalog.Rules, "garden-effects.json");
        ShownMatch shown = match.CreateShownMatch(side: 0);
        movement = new CardMovement(shown.View.Cards, CreateSpreads(), table.Size, table.Motion, stepsPerSecond);
        MatchSounds sounds = MatchSounds.Load(start.Data, effects, devices.Mixer);
        show = new MatchShow(shown, movement, table.Size, effects, table: this, devices.Graphics, faces.Font, stepsPerSecond, sounds);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasPressed("menu-select"))
        {
            show!.Finish();
        }

        // The computer players could go on at once. They wait only so that one can follow them.
        if (!show!.IsShowing && !match.IsOver)
        {
            MatchView chooser = views[match.Chooser];
            match.Do(player.Choose(chooser));
        }

        show.Step();
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.1f, 0.16f, 0.12f));
        frame.UseCamera(camera);

        foreach (ShownCard card in movement!.FromBelow.Where(card => card.Place != show!.View.Places.Outside))
        {
            DrawCard(frame, card, card.GetPose(frame.Blend));
        }

        for (int side = 0; side < 2; side++)
        {
            string life = show!.View.GetLife(side).ToString(CultureInfo.InvariantCulture);
            frame.Draw(new Text(faces!.Font, life) { Position = Pose.StandUp(FindPlayer(side)), LineHeight = 1.2f, Alignment = TextAlignment.Center, Layer = CardLayer });
        }

        show!.Draw(frame, frame.Blend, RaisedLayer, EffectLayer);
    }

    protected override void ReportState(GameState state)
    {
        state.Add("isShowing", show!.IsShowing);
        state.Add("effects", show.EffectCount);
        state.Add("life", show.View.GetLife(0));
        state.Add("otherLife", show.View.GetLife(1));
        state.Add("isOver", show.View.IsOver);
    }

    private void DrawCard(Frame frame, ShownCard shown, Pose pose)
    {
        // The view has no card for a number that the player must not know.
        if (shown.Card is not int number || show!.View.GetCard(number) is not MatchCard card)
        {
            faces!.Draw(frame, back!, new CardFaceNow(shown.IsFrontUp ? pose : pose.TurnOver(), table.Size.Width) { Layer = CardLayer });
        }
        else if (!show.IsHidden(number))
        {
            DrawCard(frame, card, show.Arrange(number, pose, frame.Blend));
        }
    }

    private CardSpread FindSpread(string name, int side)
    {
        CardSpread own = table.Spreads[name];
        return side == 0 ? own : own with { Z = -own.Z };
    }

    private CardSpread[] CreateSpreads()
    {
        MatchPlaces places = views[0].Places;
        CardSpread[] spreads = [.. places.All.Select(_ => table.Spreads["outside"])];

        for (int side = 0; side < 2; side++)
        {
            spreads[places.GetDeck(side)] = FindSpread("deck", side);
            spreads[places.GetHand(side)] = FindSpread("hand", side);
            spreads[places.GetShards(side)] = FindSpread("shards", side);
            spreads[places.GetGraveyard(side)] = FindSpread("graveyard", side);
            spreads[places.GetRow(side, "creature")] = FindSpread("creature", side);
            spreads[places.GetRow(side, "banner")] = FindSpread("banner", side);
        }

        return spreads;
    }
}
