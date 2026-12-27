// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CallASpade.Drawing;

/// <summary>Draws the table with everything on it in 3D.</summary>
internal sealed class TablePicture : IDisposable
{
    /// <summary>How far a sign lies above what is below it, so that the two do not mix.</summary>
    private const float SignLift = 0.012f;

    private readonly TableFile table;
    private readonly LookFile look;
    private readonly DraggingFile dragging;
    private readonly Light light;
    private readonly Texture white;
    private readonly Texture cardTexture;
    private readonly CardMeshes cards;
    private readonly SignPainter signs;
    private readonly Mesh tableMesh;
    private readonly Mesh holeBottom;
    private readonly Mesh nearHoney;
    private readonly Mesh farHoney;

    /// <param name="files">The numbers of the game.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="cardPicture">The picture with all cards.</param>
    /// <param name="signPicture">The picture with all signs.</param>
    public TablePicture(GameFiles files, GraphicsDevice graphics, Image cardPicture, Image signPicture)
    {
        table = files.Table;
        look = files.Look;
        dragging = files.Dragging;
        light = CreateLight(look.Light);

        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = graphics.CreateTexture(whitePixel);
        cardTexture = graphics.CreateTexture(cardPicture);
        cards = new CardMeshes(graphics, files.Setups, table.Card, look, new ScreenSize(cardPicture.Width, cardPicture.Height));
        signs = new SignPainter(graphics, look.Signs, graphics.CreateTexture(signPicture));

        TableLayout layout = new(table, dragging);
        tableMesh = graphics.CreateMesh(TableMeshes.CreateTable(table, look, layout));
        holeBottom = graphics.CreateMesh(TableMeshes.CreateHoleBottom(table.Holes.Radius, look.HoleBottom));
        nearHoney = CreateHoney(graphics, table.NearHoney);
        farHoney = CreateHoney(graphics, table.FarHoney);
    }

    /// <summary>Draws a duel.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="desk">The duel and what the player does with it.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, DuelDesk desk, float blend)
    {
        TableLayout layout = desk.Layout;
        frame.UseCamera(layout.Camera);
        frame.UseLight(light);
        frame.Draw(new MeshInstance(tableMesh, white));

        for (int hole = 0; hole < Duel.HoleCount; hole++)
        {
            DrawHole(frame, desk, hole);
        }

        DrawPiles(frame, desk);
        DrawHand(frame, desk, Side.Near);
        DrawHand(frame, desk, Side.Far);
        DrawHoney(frame, layout, Side.Near, desk.Duel.GetHoney(Side.Near), nearHoney);
        DrawHoney(frame, layout, Side.Far, desk.Duel.GetHoney(Side.Far), farHoney);

        if (desk is { CarriedCard: int carried, CarriedPose: CardPose pose })
        {
            CardPose between = desk.PreviousCarriedPose is CardPose before ? CardPose.Blend(before, pose, blend) : pose;
            DrawCard(frame, cards.Get(desk.Duel.Setup.Cards[carried]), between, Color.White);
        }
    }

    public void Dispose()
    {
        white.Dispose();
        cardTexture.Dispose();
        cards.Dispose();
        signs.Dispose();
        tableMesh.Dispose();
        holeBottom.Dispose();
        nearHoney.Dispose();
        farHoney.Dispose();
    }

    private static Light CreateLight(LightLook look)
    {
        return new Light
        {
            // The file says where the light is, and the engine wants to know where it goes.
            Direction = -new Vector3(look.Right, look.Up, look.Near),
            Color = look.Color,
            Strength = look.Strength,
            AmbientColor = look.AmbientColor,
            AmbientStrength = look.AmbientStrength,
            ShadowDistance = look.ShadowDistance,
        };
    }

    private Mesh CreateHoney(GraphicsDevice graphics, HoneyPlace place)
    {
        return graphics.CreateMesh(TableMeshes.CreateHoneyPiece(place.Radius, place.Thickness, look.Honey));
    }

    private void DrawHole(Frame frame, DuelDesk desk, int number)
    {
        Hole hole = desk.Duel.GetHole(number);
        Vector3 center = desk.Layout.GetHoleCenter(number);

        // The bottom lies a little below the last ring, so that a hole at 0 still looks like the beginning of one.
        float depth = MathF.Min(hole.Dug + 0.5f, table.Holes.DeepestSeen) * table.Holes.DepthOfOne;
        frame.Draw(new MeshInstance(holeBottom, white) { Position = center with { Y = -depth } });

        if (!hole.HasTreasure)
        {
            return;
        }

        DrawTreasure(frame, desk.Layout.GetTreasurePose(number), hole);
        DrawHoleNumbers(frame, center, hole);

        if (!desk.Duel.IsOpen(number))
        {
            signs.DrawBees(frame, center with { Y = SignLift }, look.Numbers.BeesSize);
        }
    }

    private void DrawTreasure(Frame frame, in CardPose pose, in Hole hole)
    {
        NumberPlaces numbers = look.Numbers;
        DrawCard(frame, cards.Treasure, pose, Color.White);
        Vector3 top = pose.Position + new Vector3(0f, (table.Card.Thickness * pose.Scale / 2f) + SignLift, 0f);
        signs.DrawNumber(frame, top + new Vector3(0f, 0f, numbers.DepthZ), numbers.DepthSize, look.TreasureNumbers, hole.Depth);
        signs.DrawNumber(frame, top + new Vector3(numbers.WorthX, 0f, numbers.WorthZ), numbers.WorthSize, look.TreasureNumbers, hole.Worth);
    }

    private void DrawHoleNumbers(Frame frame, Vector3 center, in Hole hole)
    {
        NumberPlaces numbers = look.Numbers;
        Vector3 place = center with { Y = SignLift, Z = table.Holes.NumbersZ };
        float shift = hole.LastTool == Tool.None ? 0f : numbers.HoleShift;
        signs.DrawTool(frame, place - new Vector3(numbers.ToolLeft, 0f, 0f), numbers.ToolSize, hole.LastTool);
        signs.DrawNumber(frame, place + new Vector3(shift, 0f, 0f), numbers.HoleSize, look.HoleNumbers, hole.Dug, hole.Depth);
    }

    private void DrawPiles(Frame frame, DuelDesk desk)
    {
        Duel duel = desk.Duel;
        DrawPile(frame, cards.Hidden, desk.Layout.GetDeckPlace(), duel.DeckCount);

        if (duel.PlayedCount > 0)
        {
            DrawPile(frame, cards.Get(duel.Setup.Cards[duel.GetPlayed()[^1]]), desk.Layout.GetPlayedPlace(), duel.PlayedCount);
        }
    }

    /// <summary>Draws a pile as one card that is as thick as all of them. Only its upper side can be seen.</summary>
    private void DrawPile(Frame frame, Mesh top, Vector3 place, int count)
    {
        float height = count * table.Card.PileThickness;

        if (height > 0f)
        {
            frame.Draw(new MeshInstance(top, cardTexture)
            {
                Position = place with { Y = height / 2f },
                Scale = new Vector3(1f, height / table.Card.Thickness, 1f),
            });
        }
    }

    private void DrawHand(Frame frame, DuelDesk desk, Side side)
    {
        ReadOnlySpan<byte> open = desk.GetOpenHand(side);
        int count = desk.GetView(side.GetOther()).OtherHandCount;
        Color tint = side == desk.Duel.Turn ? Color.White : look.WaitingHand;

        for (int index = 0; index < count; index++)
        {
            if (open.IsEmpty)
            {
                DrawCard(frame, cards.Hidden, desk.Layout.GetHandPose(side, index, count), tint);
                continue;
            }

            int card = open[index];

            if (card != desk.CarriedCard)
            {
                float lift = card == desk.Drag.Pointed ? dragging.PointedLift : 0f;
                DrawCard(frame, cards.Get(desk.Duel.Setup.Cards[card]), desk.Layout.GetHandPose(side, index, count, lift), tint);
            }
        }
    }

    private void DrawHoney(Frame frame, TableLayout layout, Side side, int count, Mesh piece)
    {
        for (int index = 0; index < count; index++)
        {
            frame.Draw(new MeshInstance(piece, white) { Position = layout.GetHoneyPlace(side, index) });
        }
    }

    private void DrawCard(Frame frame, Mesh mesh, in CardPose pose, Color tint)
    {
        frame.Draw(new MeshInstance(mesh, cardTexture)
        {
            Position = pose.Position,
            Rotation = pose.Rotation,
            Scale = new Vector3(pose.Scale),
            Tint = tint,
        });
    }
}
