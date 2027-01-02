// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Cards;
using Shvlchck.CardViews;
using Shvlchck.Core;
using Shvlchck.Dragging;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A card game on a table in 3D. The cards are thin boxes with dots in place of numbers.</summary>
internal sealed class CardGame : Game, IDragGame<int, int>
{
    private static readonly Color Back = new(0.3f, 0.25f, 0.4f);
    private static readonly Color Front = new(0.95f, 0.93f, 0.85f);

    private static readonly Dictionary<string, Color> Colors = new()
    {
        ["red"] = new Color(0.8f, 0.2f, 0.2f),
        ["blue"] = new Color(0.2f, 0.35f, 0.8f),
        ["green"] = new Color(0.2f, 0.6f, 0.3f),
    };

    private readonly Camera camera = new()
    {
        View = CameraView.Perspective,
        FieldOfView = float.DegreesToRadians(35f),
    };

    private readonly Light lamp = new() { Direction = new Vector3(0.3f, -1f, -0.3f), Strength = 0.6f, AmbientStrength = 0.5f };
    private readonly DragAndDrop<int, int> drag = new(new DragSettings { ClickDistance = 0.012f });
    private readonly List<int> hand = [];
    private readonly CardGameFile file;
    private readonly CardRules rules;
    private readonly CardView view;
    private readonly CardMovement cards;
    private readonly CardCamera cardCamera;

    private Texture? white;
    private Mesh? box;

    public CardGame(GameStart start)
    {
        file = start.Data.Read("table.json", CardGameFile.Format);
        rules = new CardRules(CardDeck.Load(start.Data, "cards.json"), start.Random);
        view = new CardView(rules.Table, side: 0);
        cards = new CardMovement(view, [file.Deck, file.Hand, file.OtherHand, file.Pile], file.Size, file.Motion, start.Data.ReadGameFile().StepsPerSecond);
        camera.LookFrom(new Vector3(0f, 12f, 8.5f), new Vector3(0f, 0f, 0.4f));
        cardCamera = CardCamera.CreateInSpace(camera);
        rules.Deal();
    }

    public IReadOnlyList<int> Things => hand;

    public IReadOnlyList<int> Places { get; } = [CardRules.Pile];

    public int? FindThing(Vector2 mouse, ScreenSize screen)
    {
        return cards.FindCard(mouse, screen, cardCamera, CardRules.Hand) is int index ? view.GetCards(CardRules.Hand)[index] : null;
    }

    public int? FindPlace(Vector2 mouse, ScreenSize screen)
    {
        return cards.FindPlace(mouse, screen, cardCamera, margin: 0.3f) is CardRules.Pile ? CardRules.Pile : null;
    }

    public bool CanDrop(int thing, int place)
    {
        return rules.Fits(thing);
    }

    protected override void Load(GameDevices devices)
    {
        Image pixel = new(width: 1, height: 1);
        pixel.SetPixel(0, 0, Color.White);
        white = devices.Graphics.CreateTexture(pixel);
        box = devices.Graphics.CreateMesh(MeshData.CreateBox(Vector3.One));
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasFocusLost)
        {
            drag.Interrupt();
        }

        view.Look(rules.Table);
        hand.Clear();

        foreach (int? card in view.GetCards(CardRules.Hand))
        {
            hand.Add(card!.Value);
        }

        if (drag.Step(ReadDrag(input), this) is { End: DragEnd.Dropped, Thing: int played })
        {
            // Movements that are still on their way end, so nobody has to wait for them.
            cards.Finish(view);
            rules.Play(played);
            view.Look(rules.Table);
        }

        cards.Pointed = drag.Pointed;

        if (drag.Carried is int carried && drag.FollowsMouse && input.MousePosition is Vector2 mouse)
        {
            cards.CarryWithMouse(carried, mouse, input.ScreenSize, cardCamera);
        }
        else if (drag.Carried is int chosen)
        {
            cards.CarryAbove(chosen, drag.IsAccepted ? drag.Place : null);
        }

        cards.Step(view);
    }

    protected override void Draw(Frame frame)
    {
        frame.UseCamera(camera);
        frame.UseLight(lamp);
        DrawBox(frame, new Pose(new Vector3(0f, -0.1f, 0f), Quaternion.Identity, 1f), Vector3.Zero, new Vector3(12f, 0.2f, 10f), new Color(0.2f, 0.35f, 0.3f));

        foreach (ShownCard card in cards.FromBelow)
        {
            DrawCard(frame, card.GetPose(frame.Blend), card.Card);
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("hand", string.Join(", ", view.GetCards(CardRules.Hand).ToArray().Select(card => view.Deck[card!.Value].Name)));
        state.Add("otherHand", view.Count(CardRules.OtherHand));
        state.Add("top", view.GetTop(CardRules.Pile) is int top ? view.Deck[top].Name : null);
    }

    private static DragInput ReadDrag(InputState input)
    {
        return new DragInput
        {
            MousePosition = input.MousePosition,
            HasMouseMoved = input.HasMouseMoved,
            ScreenSize = input.ScreenSize,
            IsGrabPressed = input.WasPressed("menu-click"),
            IsGrabReleased = input.WasReleased("menu-click"),
            StepsToNext = (input.WasPressed("menu-right") ? 1 : 0) - (input.WasPressed("menu-left") ? 1 : 0),
            IsChoosePressed = input.WasPressed("menu-select"),
            IsBackPressed = input.WasPressed("menu-back"),
        };
    }

    private void DrawCard(Frame frame, in Pose pose, int? card)
    {
        CardSize size = file.Size;
        DrawBox(frame, pose, Vector3.Zero, new Vector3(size.Width, size.Thickness, size.Height), Back);

        // The view has no number for a hidden card, so there is nothing that could be drawn by mistake.
        if (card is not int number)
        {
            return;
        }

        CardKind kind = view.Deck[number];
        float above = size.Thickness * 0.52f;
        DrawBox(frame, pose, new Vector3(0f, above, 0f), new Vector3(size.Width * 0.9f, size.Thickness * 0.1f, size.Height * 0.93f), Front);
        Color color = Colors.GetValueOrDefault(kind.Group ?? "", new Color(0.9f, 0.7f, 0.1f));

        for (int dot = 0; dot < (kind.Number ?? 1); dot++)
        {
            float length = kind.Number is null ? 0.8f : 0.16f;
            DrawBox(frame, pose, new Vector3(0f, above * 1.1f, (dot - (((kind.Number ?? 1) - 1) / 2f)) * 0.28f), new Vector3(length, size.Thickness * 0.1f, length), color);
        }
    }

    /// <param name="frame">The frame.</param>
    /// <param name="pose">Where the card is.</param>
    /// <param name="offset">The middle of the box, seen from the middle of the card.</param>
    /// <param name="size">The size of the box.</param>
    /// <param name="color">The color.</param>
    private void DrawBox(Frame frame, in Pose pose, Vector3 offset, Vector3 size, Color color)
    {
        frame.Draw(new MeshInstance(box!, white!)
        {
            Position = pose.FindPlace(offset),
            Rotation = pose.Rotation,
            Scale = size * pose.Scale,
            Tint = color,
        });
    }
}
