// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardFaces;
using Shvlchck.CardMatches;
using Shvlchck.CardViews;
using Shvlchck.Graphics;

namespace Shvlchck.CardTables;

/// <summary>Draws a card so large that all of it can be read, with what its keywords mean below it.</summary>
/// <param name="cardSize">How large a card is at its usual size.</param>
/// <param name="looks">The faces of the cards.</param>
/// <param name="writer">What writes on the table.</param>
public sealed class LargeCardPainter(CardSize cardSize, MatchCardLooks looks, TableWriter writer)
{
    /// <summary>Draws a card.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="printed">The card.</param>
    /// <param name="card">The same card in the match as it is now, or null outside of a match.</param>
    /// <param name="area">Where the card is.</param>
    /// <param name="bottom">Where the picture ends, so that the keywords have to fit above it.</param>
    /// <param name="light">Where the light is, or null for its usual place.</param>
    /// <param name="seconds">The time for everything that moves on the card.</param>
    /// <param name="layer">The layer.</param>
    public void Draw(Frame frame, PrintedCard printed, in MatchCard? card, TableArea area, float bottom, Vector3? light, float seconds, int layer)
    {
        Pose pose = new(area.Middle, Quaternion.Identity, area.Width / cardSize.Width);
        CardFaceNow face = new(pose, cardSize.Width)
        {
            Picture = looks.FindPicture?.Invoke(printed),
            LightPlace = light,
            Seconds = seconds,
            Layer = layer,
        };
        looks.Faces.DrawShadow(frame, looks.Back, face);
        looks.Faces.Draw(frame, looks.GetLarge(printed), card is MatchCard now ? looks.Show(now, face) : face);
        WriteKeywords(frame, card?.Keywords ?? printed.Keywords, area, bottom, light, layer);
    }

    private void WriteKeywords(Frame frame, KeywordSet keywords, TableArea card, float bottom, Vector3? light, int layer)
    {
        if (keywords.Count == 0)
        {
            return;
        }

        string text = looks.Explain(keywords);
        float top = card.Z + (card.Height / 2f) + 0.12f;
        float height = MathF.Min(0.36f * (1 + keywords.Count), bottom - top - 0.08f);
        TableArea place = new() { X = card.X, Z = top + (height / 2f), Width = card.Width, Height = height };
        frame.BeginTogether(Pose.StandUp(place.Middle));
        writer.DrawStone(frame, place, "page", "page", layer, light: light);
        writer.Write(frame, text, place with { Width = place.Width * 0.92f, Height = height * 0.9f }, 0.2f, "text", layer, TextAlignment.Left);
        frame.EndTogether();
    }
}
