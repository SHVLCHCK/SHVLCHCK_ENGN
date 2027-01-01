// 270101_code
// 270101_documentation
using System.Globalization;
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Cards;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Placeholders;

/// <summary>
/// Shows the cards of a game as blocks with a number, and lets them be heard. The engine moves them, and this only draws them where they
/// are. It gets what the player sees and not the table, so it knows no hidden card.
/// </summary>
public sealed class PlainCards : IDisposable
{
    /// <summary>A card has an edge, a side, a mark and a number, one above the other.</summary>
    private const int LayersOfCard = 4;

    /// <summary>Narrower than this while it turns over, a card has no room for its number.</summary>
    private const float LeastShareForNumber = 0.7f;

    private readonly PlaceholderPainters painters;
    private readonly SoundMixer mixer;
    private readonly IReadOnlyList<CardSpread> spreads;
    private readonly CardTable table;
    private readonly Camera camera;
    private readonly CardCamera cardCamera;
    private readonly Font font;
    private readonly Sound setOffSound;
    private readonly Sound turnSound;

    /// <summary>What happens once all cards lie still, or as soon as the player does something.</summary>
    private Action? later;

    /// <summary>The cards were changed, and the movement has not seen it yet.</summary>
    private bool isBehind;

    /// <param name="painters">What draws the blocks.</param>
    /// <param name="mixer">What plays the sounds.</param>
    /// <param name="table">The cards. The player is the side 0.</param>
    /// <param name="spreads">How the cards of each place lie.</param>
    /// <param name="viewTiles">How many tiles the picture shows, across and up. The middle of the table is in its middle.</param>
    public PlainCards(PlaceholderPainters painters, SoundMixer mixer, CardTable table, IReadOnlyList<CardSpread> spreads, Vector2 viewTiles)
    {
        this.painters = painters;
        this.mixer = mixer;
        this.table = table;
        this.spreads = spreads;
        Look = painters.Data.Read(CardsLook.FileName, CardsLook.Format);
        View = new CardView(table, side: 0);
        Movement = new CardMovement(View, spreads, Look.Size, Look.Motion, painters.StepsPerSecond);
        camera = new Camera { ViewHeight = viewTiles.Y, MinimumViewWidth = viewTiles.X };
        cardCamera = CardCamera.CreateFlat(camera);
        font = Font.Load(painters.Data, Look.Font, painters.Graphics);
        setOffSound = Sound.Load(painters.Data, Look.SetOffSound);
        turnSound = Sound.Load(painters.Data, Look.TurnSound);
    }

    /// <summary>Gets how the cards look.</summary>
    public CardsLook Look { get; }

    /// <summary>What the player sees.</summary>
    public CardView View { get; }

    /// <summary>Gets what moves the cards.</summary>
    public CardMovement Movement { get; }

    /// <summary>True until the player sees everything that has happened to the cards.</summary>
    public bool IsMoving => isBehind || Movement.IsMoving;

    /// <summary>Does something with the cards. Movements that are still on their way end at once, so nobody waits for them.</summary>
    public void Play(Action change)
    {
        DoLater();
        Movement.Finish(View);
        change();
        View.Look(table);
        isBehind = true;
    }

    /// <summary>
    /// Does something, and something else once that can be seen, such as to collect all cards and then to deal them. Asked again before that,
    /// it only does the rest at once.
    /// </summary>
    public void Play(Action change, Action next)
    {
        if (later is not null)
        {
            DoLater();
            return;
        }

        Play(change);
        later = next;
    }

    /// <summary>Moves the cards by one step, and plays what can be heard.</summary>
    public void Step()
    {
        Movement.Step(View);
        isBehind = false;

        foreach (CardEvent moment in Movement.Events)
        {
            if (moment.Kind != CardEventKind.Arrived)
            {
                mixer.PlayEffect(moment.Kind == CardEventKind.SetOff ? setOffSound : turnSound);
            }
        }

        Movement.ClearEvents();

        if (!Movement.IsMoving)
        {
            DoLater();
        }
    }

    /// <summary>Finds the place below the mouse, or null.</summary>
    public int? FindPlace(Vector2? mouse, ScreenSize screen)
    {
        return mouse is Vector2 position ? Movement.FindPlace(position, screen, cardCamera, Look.Margin) : null;
    }

    /// <summary>Finds the card of a place that is below the mouse, or null when there is none or it is hidden.</summary>
    public int? FindCard(Vector2 mouse, ScreenSize screen, int place)
    {
        return Movement.FindCard(mouse, screen, cardCamera, place) is int index ? View.GetCards(place)[index] : null;
    }

    /// <summary>Keeps a card at the mouse while the player carries it.</summary>
    /// <param name="card">The number of the card.</param>
    /// <param name="mouse">Where the mouse is.</param>
    /// <param name="screen">The size of the picture.</param>
    public void CarryWithMouse(int card, Vector2 mouse, ScreenSize screen)
    {
        Movement.CarryWithMouse(card, mouse, screen, cardCamera);
    }

    /// <summary>Gives what is written on a card.</summary>
    private string WriteNumber(int card)
    {
        string number = table.Deck[card].Number?.ToString(CultureInfo.InvariantCulture) ?? "";
        return Look.NumberTexts.GetValueOrDefault(number, number);
    }

    /// <summary>Writes the numbers of the cards of a place as the player sees them, with a question mark for a hidden one.</summary>
    public string WriteCards(int place)
    {
        return string.Join(" ", View.GetCards(place).ToArray().Select(card => card is int seen ? WriteNumber(seen) : "?"));
    }

    /// <param name="frame">The frame.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    /// <param name="goal">The number of the place that takes the carried card, or null.</param>
    /// <param name="counted">The numbers of the piles below which the count of their cards is written.</param>
    public void Draw(Frame frame, float blend, int? goal, params ReadOnlySpan<int> counted)
    {
        frame.UseCamera(camera);
        frame.Clear(painters.Blocks.Look.Floor);
        Vector2 size = new(Look.Size.Width, Look.Size.Height);

        for (int place = 0; place < spreads.Count; place++)
        {
            FlatCard spot = FlatCard.From(spreads[place].GetPose(index: 0, count: 1, Look.Size));

            // A row is often wider than one card, so only a pile has a line around it.
            if (spreads[place].Spacing == 0f)
            {
                float edge = painters.Blocks.Look.LineTiles;
                DrawPart(frame, spot, size + new Vector2(2f * edge), place == goal ? Look.Goal : Look.Place, layer: 0);
                DrawPart(frame, spot, size, painters.Blocks.Look.Floor, layer: 1);
            }

            if (counted.Contains(place))
            {
                Write(frame, Movement.CountLying(place).ToString(CultureInfo.InvariantCulture), spot.Center - new Vector2(0f, size.Y * 0.75f), Look.CountTiles, Look.Front, layer: 2);
            }
        }

        for (int index = 0; index < Movement.FromBelow.Count; index++)
        {
            DrawCard(frame, Movement.FromBelow[index], size, blend, layer: (index + 1) * LayersOfCard);
        }
    }

    /// <summary>Frees the font.</summary>
    public void Dispose()
    {
        font.Dispose();
    }

    private void DoLater()
    {
        if (later is Action next)
        {
            later = null;
            Play(next);
        }
    }

    private void DrawCard(Frame frame, ShownCard card, Vector2 size, float blend, int layer)
    {
        FlatCard flat = FlatCard.From(card.GetPose(blend));
        Vector2 inner = size - new Vector2(painters.Blocks.Look.LineTiles / 2f);
        DrawPart(frame, flat, size, Look.Edge, layer);

        // A card that nobody knows has a back on both sides.
        if (!flat.IsFrontUp || card.Card is not int number)
        {
            DrawPart(frame, flat, inner, Look.Back, layer + 1);
            DrawPart(frame, flat, inner * 0.6f, Look.BackMark, layer + 2);
            return;
        }

        Color color = Look.Groups.GetValueOrDefault(table.Deck[number].Group ?? "", Look.Edge);
        DrawPart(frame, flat, inner, Look.Front, layer + 1);
        Vector2 stripe = inner * new Vector2(1f, 0.16f);
        Vector2 up = new Vector2(-MathF.Sin(flat.Turn), MathF.Cos(flat.Turn)) * ((inner.Y - stripe.Y) * flat.Scale.Y / 2f);
        DrawPart(frame, flat with { Center = flat.Center + up }, stripe, color, layer + 2);
        DrawPart(frame, flat with { Center = flat.Center - up }, stripe, color, layer + 2);

        if (flat.Scale.X > LeastShareForNumber * flat.Scale.Y)
        {
            Write(frame, WriteNumber(number), flat.Center, size.Y * flat.Scale.Y * Look.NumberShare, color, layer + 3);
        }
    }

    private void DrawPart(Frame frame, in FlatCard card, Vector2 size, Color color, int layer)
    {
        painters.Blocks.DrawTurned(frame, card.Center, size * card.Scale, card.Turn, color, layer);
    }

    private void Write(Frame frame, string words, Vector2 middle, float height, Color color, int layer)
    {
        frame.Draw(new Text(font, words)
        {
            Position = new Vector3(middle.X, middle.Y + (height / 2f), 0f),
            LineHeight = height,
            Alignment = TextAlignment.Center,
            Color = color,
            Layer = layer,
        });
    }
}
