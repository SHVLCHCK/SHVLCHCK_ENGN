// 270102_code
// 270102_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.CardFaces;
using Shvlchck.CardMatches;
using Shvlchck.CardMatchViews;
using Shvlchck.CardViews;
using Shvlchck.Graphics;

namespace Shvlchck.CardTables;

/// <summary>Draws the table, all cards on it, and what one needs to know about both sides.</summary>
internal sealed class MatchPainter
{
    private const int BarLayer = 1;
    private const int ShadowLayer = 2;
    private const int CardLayer = 3;
    private const int LineLayer = 4;
    private const int RaisedLayer = 5;
    private const int EffectLayer = 6;
    private const int DraggedLayer = 7;
    private const int PageLayer = 8;
    private const int MessageLayer = 9;
    private const int ButtonLayer = 10;
    private const int ReadingLayer = 11;

    private readonly CardTableFile file;
    private readonly MatchCardLooks looks;
    private readonly TableWriter writer;
    private readonly TableButtonPainter buttons;
    private readonly LargeCardPainter largeCard;
    private readonly Dictionary<int, List<string>> marksByCard = [];
    private readonly Dictionary<(int Ready, int All), string> shardTexts = [];
    private TableNow now = new();
    private Vector3? light;

    public MatchPainter(CardTableFile file, MatchCardLooks looks)
    {
        this.file = file;
        this.looks = looks;
        writer = new TableWriter(file, looks.Faces);
        buttons = new TableButtonPainter(writer);
        largeCard = new LargeCardPainter(file.CardSize, looks, writer);
    }

    /// <summary>Draws a match as it is shown now.</summary>
    public void Draw(Frame frame, MatchShow show, TableMap map, MatchControl control, in TableNow next)
    {
        MatchView view = show.View;
        Begin(frame, next);
        DrawBar(frame, view, map, control, CardMatchTable.OwnSide);
        DrawBar(frame, view, map, control, CardMatchTable.OtherSide);
        DrawCards(frame, show, map, control);
        DrawBlocks(frame, show, map, control);
        show.Draw(frame, now.Blend, RaisedLayer, EffectLayer);
        DrawPage(frame, view, control);
        buttons.Draw(frame, control.Buttons, now.Pointed, light, ButtonLayer);
        DrawWords(frame, view, control);
        DrawReading(frame);
    }

    private void Begin(Frame frame, in TableNow next)
    {
        now = next;
        light = writer.FindLight(now.Mouse);
        writer.Begin(frame, now.Seconds);
    }

    private void DrawCards(Frame frame, MatchShow show, TableMap map, MatchControl control)
    {
        MatchPlaces places = show.View.Places;

        for (int index = 0; index < map.Movement.FromBelow.Count; index++)
        {
            ShownCard shown = map.Movement.FromBelow[index];
            bool isResting = !shown.IsFlying && !shown.IsCarried;
            bool isHidden = shown.Card is int card && show.IsHidden(card);

            if (isHidden || (isResting && (shown.Place == places.Outside || IsShards(shown.Place) || IsCoveredInPile(map, places, shown))))
            {
                continue;
            }

            DrawCard(frame, show, map, control, shown);
        }

        bool IsShards(int place)
        {
            return place == places.GetShards(CardMatchTable.OwnSide) || place == places.GetShards(CardMatchTable.OtherSide);
        }
    }

    /// <summary>Only the upper two cards of a deck or a graveyard are drawn.</summary>
    private static bool IsCoveredInPile(TableMap map, MatchPlaces places, ShownCard shown)
    {
        for (int side = CardMatchTable.OwnSide; side <= CardMatchTable.OtherSide; side++)
        {
            if (shown.Place == places.GetDeck(side) || shown.Place == places.GetGraveyard(side))
            {
                IReadOnlyList<ShownCard> pile = map.Movement.GetCards(shown.Place);
                int last = pile.Count - 1;

                // A card that is still on its way is the last one, and what it will cover can be seen until then.
                while (last > 0 && pile[last].IsFlying)
                {
                    last--;
                }

                return pile[last] != shown && (last == 0 || pile[last - 1] != shown);
            }
        }

        return false;
    }

    private void DrawCard(Frame frame, MatchShow show, TableMap map, MatchControl control, ShownCard shown)
    {
        MatchView view = show.View;
        Pose pose = shown.GetPose(now.Blend);
        CardFaceNow face = new(pose, file.CardSize.Width) { LightPlace = light, Seconds = now.Seconds, Layer = CardLayer };

        if (shown.Card is not int number || view.GetCard(number) is not MatchCard card)
        {
            looks.Faces.DrawShadow(frame, looks.Back, face with { Layer = ShadowLayer });
            looks.Faces.Draw(frame, looks.Back, shown.IsFrontUp ? face : face with { Pose = pose.TurnOver() });
            return;
        }

        bool isPointed = now.Pointed == TableSpot.OfCard(number);
        pose = show.Arrange(number, Arrange(pose, card, view, control, isPointed), now.Blend);
        int layer = number == now.Dragged ? DraggedLayer : show.IsRaised(number) ? RaisedLayer : CardLayer;
        face = looks.Show(card, face with
        {
            Pose = pose,
            Seed = number * 0.37f % 1f,
            Picture = looks.FindPicture?.Invoke(card.Printed),
            Marks = ListMarks(card, view, control, isPointed),
            Layer = layer,
        });

        looks.Faces.DrawShadow(frame, looks.Back, face with { Layer = layer == CardLayer ? ShadowLayer : LineLayer });
        looks.Faces.Draw(frame, looks.GetSmall(card.Printed), looks.Back, face, map.Camera.Target + new Vector3(0f, 100f, 0f));
    }

    /// <summary>A card tilts toward the mouse, a tired one is turned a little, and one that attacks comes forward.</summary>
    private Pose Arrange(Pose pose, in MatchCard card, MatchView view, MatchControl control, bool isPointed)
    {
        if (isPointed && now.Tilt != Vector2.Zero)
        {
            pose = CardTilt.Apply(pose, now.Tilt, file.TiltDegrees);
        }

        // Cards that attack already are moved by the show of the match.
        if (IsIn(control.Attackers, card.Number))
        {
            float forward = card.Side == CardMatchTable.OwnSide ? -file.AttackStep : file.AttackStep;
            pose = pose with { Position = pose.Position + new Vector3(0f, 0f, forward) };
        }
        else if (card.IsExhausted && !card.IsAttacking && IsOnTable(card, view))
        {
            pose = pose with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -float.DegreesToRadians(file.TiredDegrees)) * pose.Rotation };
        }

        return pose;
    }

    private List<string> ListMarks(in MatchCard card, MatchView view, MatchControl control, bool isPointed)
    {
        if (!marksByCard.TryGetValue(card.Number, out List<string>? marks))
        {
            marks = [];
            marksByCard.Add(card.Number, marks);
        }

        marks.Clear();
        int number = card.Number;
        bool isOnTable = IsOnTable(card, view);
        bool isAttacking = card.IsAttacking || IsIn(control.Attackers, number);
        bool isBlocking = IsBlocking(view.Blocks, number) || IsBlocking(control.Blocks, number);
        Add(control.ChosenCard == number, "chosen");
        Add(isPointed && control.ChosenCard != number, "pointed");
        Add(control.CanUse(number) && !isAttacking && !isBlocking, "playable");
        Add(isAttacking, "attacking");
        Add(isBlocking, "blocking");
        Add(isOnTable && card.Keywords.Contains(CardKeyword.Shielded) && !card.HasUsedShield, "shielded");
        Add(isOnTable && card.IsExhausted && !isAttacking, "tired");
        Add(isOnTable && card.IsFrozen, "frozen");
        Add(isOnTable && card.CameThisTurn && card.Printed.KindRules.Fights == true && card.Side == view.ActiveSide
            && !card.IsExhausted && !card.Keywords.Contains(CardKeyword.AttacksAtOnce), "fresh");
        Add(control.IsTarget(TableSpot.OfCard(number)), "target");
        return marks;

        void Add(bool isSo, string mark)
        {
            if (isSo)
            {
                marks.Add(mark);
            }
        }
    }

    private static bool IsOnTable(in MatchCard card, MatchView view)
    {
        return card.Place != view.Places.GetHand(card.Side) && card.Place != view.Places.GetGraveyard(card.Side);
    }

    private static bool IsIn(IReadOnlyList<int> numbers, int number)
    {
        for (int index = 0; index < numbers.Count; index++)
        {
            if (numbers[index] == number)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsBlocking(ReadOnlySpan<MatchBlock> blocks, int number)
    {
        foreach (MatchBlock block in blocks)
        {
            if (block.Blocker == number)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsBlocking(IReadOnlyList<MatchBlock> blocks, int number)
    {
        for (int index = 0; index < blocks.Count; index++)
        {
            if (blocks[index].Blocker == number)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Draws the life, the shards, and the numbers of cards of one side.</summary>
    private void DrawBar(Frame frame, MatchView view, TableMap map, MatchControl control, int side)
    {
        TableBar bar = file.GetBar(side);
        MatchPlaces places = view.Places;
        TableSpot player = TableSpot.OfPlayer(side);
        writer.DrawStone(frame, bar.Life, "heart", "life", BarLayer, "lifeDeep", light: light, sign: "heart");

        if (view.ActiveSide == side && !view.IsOver)
        {
            writer.DrawStone(frame, bar.Name.Grow(0.06f), "turnGlow", "turnGlow", BarLayer, halo: 0.3f);
        }

        if (control.IsTarget(player) || now.Pointed == player)
        {
            string color = control.IsTarget(player) ? "target" : "pointed";
            writer.DrawStone(frame, bar.Life.Grow(0.25f), "targetRing", color, LineLayer, seconds: now.Seconds, halo: 0.5f);
        }

        writer.Write(frame, WriteNumber(Math.Max(0, view.GetLife(side))), bar.Life, bar.Life.Height * 0.62f, "text", BarLayer);
        writer.DrawStone(frame, bar.Name, "plate", "plate", BarLayer, light: light);
        writer.Write(frame, side == CardMatchTable.OwnSide ? now.OwnName : now.OtherName, bar.Name, bar.Name.Height * 0.62f, "text", BarLayer);
        DrawCount(frame, bar.DeckCount, "deck", view.Cards.Count(places.GetDeck(side)));
        DrawCount(frame, bar.GraveyardCount, "grave", view.Cards.Count(places.GetGraveyard(side)));
        DrawCount(frame, bar.HandCount, "hand", view.Cards.Count(places.GetHand(side)));

        if (bar.Shards is TableArea shards)
        {
            DrawShards(frame, view, map, shards, side);
        }

        if (now.Pointed == new TableSpot(TableSpot.Graveyard, side))
        {
            writer.DrawStone(frame, bar.GraveyardCount.Grow(0.08f), "turnGlow", "pointed", LineLayer, halo: 0.3f);
        }
    }

    private void DrawCount(Frame frame, TableArea place, string sign, int count)
    {
        TableArea half = place with { X = place.X - (place.Width / 4f), Width = place.Height, Height = place.Height };
        writer.DrawStone(frame, half, "sign", "sign", BarLayer, light: light, sign: sign);
        writer.Write(frame, WriteNumber(count), place with { X = place.X + (place.Width / 4f), Width = place.Width / 2f }, place.Height, "text", BarLayer);
    }

    /// <summary>A shard that can be used is a bright gem, and a spent one a dark stone in its place.</summary>
    private void DrawShards(Frame frame, MatchView view, TableMap map, TableArea place, int side)
    {
        int count = view.Cards.Count(view.Places.GetShards(side));
        float size = place.Height;

        for (int index = 0; index < Math.Max(map.MostShards, count); index++)
        {
            TableArea gem = map.FindShard(place, index, count);

            if (index >= count)
            {
                writer.DrawStone(frame, gem, "emptyShard", "empty", BarLayer);
                continue;
            }

            MatchShard shard = view.GetShard(side, index);
            string color = shard.Group ?? file.ColorWithoutGroup!;
            writer.DrawStone(frame, gem, shard.IsSpent ? "spentShard" : "shard", shard.IsSpent ? "spent" : color, BarLayer, "outline", light: light);
        }

        writer.Write(
            frame, WriteShards(view.CountReadyShards(side), count),
            place with { X = place.X + (place.Width / 2f), Width = size * 2f }, size * 0.8f, "text", BarLayer, TextAlignment.Left);
    }

    /// <summary>Draws a line from each blocker to its attacker, and from a card to what the player points at as its target.</summary>
    private void DrawBlocks(Frame frame, MatchShow show, TableMap map, MatchControl control)
    {
        // A blocker that stands before its attacker needs no line any more.
        for (int index = 0; index < control.Blocks.Count; index++)
        {
            MatchBlock block = control.Blocks[index];
            DrawLine(frame, map.FindCard(block.Blocker), map.FindCard(block.Attacker), "blockLine");
        }

        if (control.ChosenCard is int card && control.IsChoosingTarget)
        {
            Vector3? end = now.Pointed is TableSpot spot && control.IsTarget(spot) ? control.FindMiddle(spot) : now.Mouse;
            DrawLine(frame, map.FindCard(card), end, "target");
        }
    }

    private void DrawLine(Frame frame, Vector3? from, Vector3? to, string color)
    {
        if (from is not Vector3 start || to is not Vector3 end)
        {
            return;
        }

        Vector3 way = (end - start) with { Y = 0f };
        float length = way.Length();

        if (length < 0.1f)
        {
            return;
        }

        // It ends at the edge of a card, so that its name and numbers stay readable.
        Vector3 middle = (start + end) / 2f;
        length = MathF.Max(length - (2f * file.LineGap), length * 0.3f);
        TableArea place = new() { X = middle.X, Z = middle.Z, Width = length, Height = 0.05f };
        writer.DrawStone(frame, place, "line", color, LineLayer, turn: -MathF.Atan2(way.Z, way.X), halo: 0.5f);
    }

    private void DrawPage(Frame frame, MatchView view, MatchControl control)
    {
        if (control.GraveyardSide is null)
        {
            return;
        }

        writer.DrawStone(frame, file.GraveyardPage.Area, "page", "page", PageLayer, light: light);

        for (int index = 0; index < control.GraveyardCards.Count; index++)
        {
            int number = control.GraveyardCards[index];

            if (view.GetCard(number) is MatchCard card)
            {
                bool isPointed = now.Pointed == new TableSpot(TableSpot.GraveyardCard, number);
                Pose pose = new(control.FindPlaceOnPage(index), Quaternion.Identity, file.GraveyardPage.Scale);
                looks.Faces.Draw(frame, looks.GetSmall(card.Printed), new CardFaceNow(pose, file.CardSize.Width)
                {
                    Picture = looks.FindPicture?.Invoke(card.Printed),
                    LightPlace = light,
                    Seconds = now.Seconds,
                    Seed = number * 0.37f % 1f,
                    Marks = isPointed ? PointedMark : null,
                    Layer = PageLayer,
                });
            }
        }
    }

    private static readonly string[] PointedMark = ["pointed"];

    private void DrawWords(Frame frame, MatchView view, MatchControl control)
    {
        if (control.Message.Length > 0)
        {
            // What ended the match is written larger than everything else.
            TableArea place = view.IsOver ? file.EndMessage : control.GraveyardSide is null ? file.Message : file.GraveyardTitle;
            frame.BeginTogether(Pose.StandUp(place.Middle));
            writer.DrawStone(frame, place, "message", control.IsRefusal ? "refusal" : "message", MessageLayer, light: light);
            writer.Write(frame, control.Message, place with { Width = place.Width * 0.92f }, place.Height * 0.62f, "text", MessageLayer);
            frame.EndTogether();
        }

        for (int line = 0; line < now.Log.Count; line++)
        {
            float height = file.Log.Height / file.LogLines;
            float down = (line - ((file.LogLines - 1) / 2f) + (file.LogLines - now.Log.Count)) * height;
            bool isNewest = line == now.Log.Count - 1;
            writer.Write(
                frame, now.Log[line], file.Log with { Z = file.Log.Z + down, Height = height }, height * 0.82f, "text", BarLayer, TextAlignment.Left, isNewest ? 1f : 0.62f);
        }
    }

    /// <summary>Draws a card so large that all of it can be read, with what its keywords mean.</summary>
    private void DrawReading(Frame frame)
    {
        if (now.Reading is PrintedCard printed)
        {
            TableArea area = file.Reading with { X = now.IsReadingLeft ? -MathF.Abs(file.Reading.X) : MathF.Abs(file.Reading.X) };
            largeCard.Draw(frame, printed, now.ReadingNow, area, file.ViewHeight / 2f, light, now.Seconds, ReadingLayer);
        }
    }

    private static readonly string[] KeptNumbers = [.. Enumerable.Range(0, 100).Select(number => number.ToString(CultureInfo.InvariantCulture))];

    /// <summary>Each text is made only once, so that drawing makes no garbage.</summary>
    private string WriteShards(int ready, int all)
    {
        if (!shardTexts.TryGetValue((ready, all), out string? text))
        {
            text = $"{WriteNumber(ready)}/{WriteNumber(all)}";
            shardTexts.Add((ready, all), text);
        }

        return text;
    }

    private static string WriteNumber(int number)
    {
        return number is >= 0 and < 100 ? KeptNumbers[number] : number.ToString(CultureInfo.InvariantCulture);
    }
}
