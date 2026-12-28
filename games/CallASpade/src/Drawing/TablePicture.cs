// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Moving;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Games.CallASpade.Showing;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CallASpade.Drawing;

/// <summary>Draws the table with everything on it in 3D.</summary>
internal sealed class TablePicture : IDisposable
{
    /// <summary>How far a sign lies above what is below it, so that the two do not mix.</summary>
    private const float SignLift = 0.012f;

    private readonly TableFile table;
    private readonly LookFile look;
    private readonly Light light;
    private readonly Texture white;
    private readonly SpriteSheet whiteSheet;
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
        light = CreateLight(look.Light);

        Image whitePixel = new(1, 1);
        whitePixel.SetPixel(0, 0, Color.White);
        white = graphics.CreateTexture(whitePixel);
        whiteSheet = new SpriteSheet(white, pixelsPerUnit: 1f);
        cardTexture = graphics.CreateTexture(cardPicture, smallerCopies: look.Cards.SmallerCopies);
        cards = new CardMeshes(graphics, files.Setups, table.Card, look, new ScreenSize(cardPicture.Width, cardPicture.Height));
        signs = new SignPainter(
            graphics, look.Signs, graphics.CreateTexture(signPicture, smallerCopies: look.Signs.SmallerCopies));

        TableLayout layout = new(table, files.Dragging);
        tableMesh = graphics.CreateMesh(TableMeshes.CreateTable(table, look, layout));
        holeBottom = graphics.CreateMesh(TableMeshes.CreateHoleBottom(table.Holes.Radius, look.HoleBottom));
        nearHoney = CreateHoney(graphics, table.NearHoney);
        farHoney = CreateHoney(graphics, table.FarHoney);
    }

    /// <summary>Draws a duel.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="desk">The duel and what the player does with it.</param>
    /// <param name="movement">Where everything is on its way.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, DuelDesk desk, TableMovement movement, float blend)
    {
        frame.UseCamera(desk.Layout.Camera);
        frame.ShakeView(movement.GetShake(blend));
        frame.UseLight(light);
        frame.Draw(new MeshInstance(tableMesh, white));

        for (int hole = 0; hole < Duel.HoleCount; hole++)
        {
            DrawHole(frame, desk.Layout.GetHoleCenter(hole), movement.GetHole(hole), blend);
        }

        DrawPiles(frame, desk, movement);
        DrawHand(frame, desk, movement.GetHand(Side.Near), blend);
        DrawHand(frame, desk, movement.GetHand(Side.Far), blend);
        DrawHoney(frame, movement.GetHoney(Side.Near), nearHoney, blend);
        DrawHoney(frame, movement.GetHoney(Side.Far), farHoney, blend);

        foreach (FallingCard card in movement.Falling)
        {
            DrawCard(frame, desk, card.Card, Color.White, blend);
        }

        if (movement.Shown is MovingCard shown)
        {
            DrawCard(frame, desk, shown, Color.White, blend);
        }

        movement.Bits.Draw(frame, whiteSheet, blend);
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

    private void DrawHole(Frame frame, Vector3 center, HoleMovement movement, float blend)
    {
        frame.Draw(new MeshInstance(holeBottom, white) { Position = center with { Y = -movement.GetDepthBetween(blend) } });

        if (movement.LeavingHole is Hole left)
        {
            DrawTreasure(frame, movement.Leaving.GetBetween(blend), left);
        }

        if (!movement.IsTreasureSeen)
        {
            return;
        }

        DrawTreasure(frame, movement.Treasure.GetBetween(blend), movement.Seen);
        DrawHoleNumbers(frame, center, movement.Seen);

        if (!movement.IsOpen)
        {
            signs.DrawBees(frame, LieFlat(center), new Vector3(0f, SignLift, 0f), look.Numbers.BeesSize);
        }
    }

    private void DrawTreasure(Frame frame, in Pose pose, in Hole hole)
    {
        NumberPlaces numbers = look.Numbers;
        DrawCard(frame, cards.Treasure, pose, Color.White);

        // The places of the numbers are meant for a treasure that lies behind its hole, where it is smaller than other cards.
        float usualScale = table.Holes.TreasureScale;
        Pose surface = pose with { Scale = pose.Scale / usualScale };
        float top = (table.Card.Thickness * usualScale / 2f) + SignLift;
        signs.DrawNumber(frame, surface, new Vector3(0f, top, numbers.DepthZ), numbers.DepthSize, look.TreasureNumbers, hole.Depth);
        signs.DrawNumber(
            frame, surface, new Vector3(numbers.WorthX, top, numbers.WorthZ), numbers.WorthSize, look.TreasureNumbers, hole.Worth);
    }

    private void DrawHoleNumbers(Frame frame, Vector3 center, in Hole hole)
    {
        NumberPlaces numbers = look.Numbers;
        Pose surface = LieFlat(center);
        Vector3 place = new(0f, SignLift, table.Holes.NumbersZ);
        float shift = hole.LastTool == Tool.None ? 0f : numbers.HoleShift;
        signs.DrawTool(frame, surface, place with { X = -numbers.ToolLeft }, numbers.ToolSize, hole.LastTool);
        signs.DrawNumber(frame, surface, place with { X = shift }, numbers.HoleSize, look.HoleNumbers, hole.Dug, hole.Depth);
    }

    private void DrawPiles(Frame frame, DuelDesk desk, TableMovement movement)
    {
        Duel duel = desk.Duel;
        int played = duel.PlayedCount - movement.Falling.Count;
        DrawPile(frame, cards.Hidden, desk.Layout.GetDeckPlace(), movement.CountDeck(desk));

        if (played > 0)
        {
            DrawPile(frame, cards.Get(duel.Setup.Cards[duel.GetPlayed()[played - 1]]), desk.Layout.GetPlayedPlace(), played);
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

    private void DrawHand(Frame frame, DuelDesk desk, HandMovement hand, float blend)
    {
        Color light = Color.Blend(look.WaitingHand, Color.White, hand.Light);

        foreach (MovingCard card in hand.Cards)
        {
            // A card that waits is still a part of the pile.
            if (!card.Pose.IsWaiting)
            {
                DrawCard(frame, desk, card, light, blend);
            }
        }
    }

    private void DrawHoney(Frame frame, HoneyMovement honey, Mesh mesh, float blend)
    {
        foreach (SmoothedPose piece in honey.Pieces)
        {
            if (!piece.IsWaiting)
            {
                frame.Draw(new MeshInstance(mesh, white) { Position = piece.GetBetween(blend).Position });
            }
        }
    }

    private void DrawCard(Frame frame, DuelDesk desk, MovingCard card, Color tint, float blend)
    {
        Mesh mesh = card.Card is int number ? cards.Get(desk.Duel.Setup.Cards[number]) : cards.Hidden;
        DrawCard(frame, mesh, card.Pose.GetBetween(blend), tint);
    }

    private void DrawCard(Frame frame, Mesh mesh, in Pose pose, Color tint)
    {
        frame.Draw(new MeshInstance(mesh, cardTexture)
        {
            Position = pose.Position,
            Rotation = pose.Rotation,
            Scale = new Vector3(pose.Scale),
            Tint = tint,
        });
    }

    private static Pose LieFlat(Vector3 place)
    {
        return new Pose(place, Quaternion.Identity, Scale: 1f);
    }
}
