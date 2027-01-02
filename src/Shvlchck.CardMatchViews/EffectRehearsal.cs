// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardMatches;
using Shvlchck.CardViews;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.CardMatchViews;

/// <summary>
/// Draws every effect once, too small to be seen. The graphics card prepares itself for each style when it is drawn for the first time, and that can
/// take long. With this, the match waits before its first picture and not in the middle of the first fight.
/// </summary>
/// <param name="graphics">The graphics card.</param>
/// <param name="effects">The effects.</param>
/// <param name="wordFont">The font for numbers and words, or null when no effect has any.</param>
internal sealed class EffectRehearsal(GraphicsDevice graphics, MatchEffects effects, Font? wordFont)
{
    private const int MostThings = 4000;
    private const int Moments = 8;
    private const float SecondsBetween = 0.08f;

    /// <summary>A card is about as large as one, so this is far below one pixel.</summary>
    private const float Size = 0.0001f;

    private readonly EffectPlayer player = new(graphics, ParticleView.Flat, MostThings, Math.Max(effects.All.Count(), 1)) { WordFont = wordFont, CalmShare = 0f, IsCalm = true };

    /// <param name="frame">The picture.</param>
    /// <param name="place">A place on the table that is seen.</param>
    /// <param name="standIn">A picture that no card uses yet.</param>
    /// <param name="card">Any card to draw in it.</param>
    /// <param name="cardLayer">The layer for cards that burn, break or appear.</param>
    /// <param name="effectLayer">The layer for the effects.</param>
    public void Draw(Frame frame, Vector3 place, CardStandIn standIn, in MatchCard card, int cardLayer, int effectLayer)
    {
        Pose tiny = new(place, Quaternion.Identity, Size);
        List<FigureLook> looks = [];
        standIn.Begin(card, tiny, follows: false);

        foreach (Effect effect in effects.All)
        {
            PlayingEffect playing = player.Start(effect, place, seed: 1);
            playing.Adjust(size: Size);
            playing.ReachTo(place + new Vector3(Size, 0f, 0f));

            // Words are always large enough to be read, and letters need no preparation.
            playing.SayNothing();
            FigureLook look = standIn.CreateLook(tiny.Scale);
            playing.ShowOn(look);
            looks.Add(look);
        }

        for (int moment = 0; moment < Moments; moment++)
        {
            player.Step(SecondsBetween);
            player.Draw(frame, blend: 1f, effectLayer);
            DrawChangedLooks(frame, standIn, looks, cardLayer);
        }

        standIn.End();
        player.Clear();
    }

    private static void DrawChangedLooks(Frame frame, CardStandIn standIn, List<FigureLook> looks, int cardLayer)
    {
        foreach (FigureLook look in looks)
        {
            if (look.IsChanged)
            {
                standIn.DrawWith(look, frame, blend: 1f, cardLayer);
            }
        }
    }
}
