// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Grid;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Graphics;
using Shvlchck.Menus;

namespace Shvlchck.Games.TurnedEarth.Drawing;

/// <summary>Draws the texts and buttons over a battle.</summary>
internal sealed class HudPainter(HudFile hud, HudLayout layout, SpriteSheet white, Font font)
{
    /// <summary>Draws everything but a notice.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="commander">The battle and what is chosen.</param>
    /// <param name="pointed">The tile that the player points at, or null.</param>
    /// <param name="pointedButton">The button below the mouse, or null.</param>
    public void Draw(Frame frame, Commander commander, GridPlace? pointed, HudAction? pointedButton)
    {
        Battle battle = commander.Battle;
        DrawPanel(frame, hud.Turn, OfferText.Fill(
            hud.Turn.Text, ("side", battle.Turn == Side.Villagers ? hud.Texts.Villagers : hud.Texts.Raiders), ("round", battle.Round)));
        DrawPanel(frame, hud.Offer, OfferText.Fill(hud.Offer.Text, ("text", OfferText.Describe(commander, hud.Texts))));

        if (pointed is GridPlace tile && battle.FindPieceAt(tile) is int piece and not Battle.Nobody)
        {
            DrawPanel(frame, hud.Somebody, DescribeSomebody(battle, piece));
        }

        foreach ((HudAction action, HudButton button) in layout.Buttons)
        {
            DrawButton(frame, button, isPointed: action == pointedButton, isUseful: IsUseful(commander, action));
        }
    }

    /// <summary>Draws a message to whoever changes the data files.</summary>
    public void DrawNotice(Frame frame, string text)
    {
        // The message can have characters of a file that the font does not have.
        string drawable = string.Concat(text.Select(character => character == '\n' || font.CanDraw(character.ToString()) ? character : ' '));
        DrawPanel(frame, hud.Notice, OfferText.Fill(hud.Notice.Text, ("text", drawable)));
    }

    private static bool IsUseful(Commander commander, HudAction action)
    {
        return action switch
        {
            HudAction.TakeBack => commander.CanTakeBack,
            HudAction.Finish => commander.Chosen != Battle.Nobody,
            _ => true,
        };
    }

    private string DescribeSomebody(Battle battle, int piece)
    {
        PieceKind kind = battle.GetKind(piece);
        PieceState state = battle.GetPiece(piece);
        return OfferText.Fill(
            hud.Somebody.Text,
            ("name", battle.Setup.Pieces[piece].Name),
            ("ground", battle.Setup.Map.GetGround(state.Place).Name),
            ("hearts", state.Hearts),
            ("mostHearts", kind.Hearts),
            ("steps", kind.Steps),
            ("strike", kind.Blow.Name));
    }

    private void DrawPanel(Frame frame, HudPanel panel, string content)
    {
        DesignFit fit = layout.GetFit(frame.ScreenSize);
        Text text = new(font, content)
        {
            LineHeight = panel.Style.LineHeight * fit.Scale,
            WrapWidth = (panel.Width - (2f * hud.PanelMargin)) * fit.Scale,
            Color = panel.Style.Color,
        };
        Vector2 size = new(panel.Width, (text.Measure().Y / fit.Scale) + (2f * hud.PanelMargin));
        Vector2 corner = new(panel.X, panel.GrowsUp ? panel.Y - size.Y : panel.Y);
        DrawBox(frame, fit, corner, size, hud.PanelColor);
        frame.DrawOnScreen(text with { Position = new Vector3(fit.ToScreen(corner + new Vector2(hud.PanelMargin)), 0f) });
    }

    private void DrawButton(Frame frame, HudButton button, bool isPointed, bool isUseful)
    {
        HudButtons buttons = hud.Buttons;
        DesignFit fit = layout.GetFit(frame.ScreenSize);
        float share = isUseful ? 1f : buttons.IdleShare;
        Color color = isPointed && isUseful ? buttons.PointedColor : buttons.Color;
        Vector2 corner = new(button.X, button.Y);
        Vector2 size = new(button.Width, button.Height);
        DrawBox(frame, fit, corner, size, color with { Alpha = color.Alpha * share });

        Vector2 textTop = corner + new Vector2(size.X / 2f, (size.Y - buttons.Style.LineHeight) / 2f);
        frame.DrawOnScreen(new Text(font, button.Text)
        {
            LineHeight = buttons.Style.LineHeight * fit.Scale,
            Position = new Vector3(fit.ToScreen(textTop), 0f),
            Alignment = TextAlignment.Center,
            Color = buttons.Style.Color with { Alpha = buttons.Style.Color.Alpha * share },
        });
    }

    private void DrawBox(Frame frame, DesignFit fit, Vector2 corner, Vector2 size, Color color)
    {
        frame.DrawOnScreen(new Sprite(white)
        {
            Position = new Vector3(fit.ToScreen(corner + (size / 2f)), 0f),
            Size = size * fit.Scale,
            Tint = color,
        });
    }
}
