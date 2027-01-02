// 270102_code
// 270102_documentation
using Shvlchck.CardMatches;
using Shvlchck.CardViews;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.CardMatchViews;

/// <summary>The pictures that are seen in place of cards on which an effect acts. There are a few, which are used again and again.</summary>
internal sealed class CardStandIns : IDisposable
{
    private const int Most = 10;
    private readonly CardStandIn[] all = new CardStandIn[Most];

    public CardStandIns(GraphicsDevice graphics, IMatchTable table, CardSize size)
    {
        for (int index = 0; index < all.Length; index++)
        {
            all[index] = new CardStandIn(graphics, table, size);
        }
    }

    /// <summary>One that is free at the beginning.</summary>
    public CardStandIn First => all[0];

    public bool HasAny
    {
        get
        {
            foreach (CardStandIn standIn in all)
            {
                if (standIn.Card is not null)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public CardStandIn? Find(int card)
    {
        foreach (CardStandIn standIn in all)
        {
            if (standIn.Card == card)
            {
                return standIn;
            }
        }

        return null;
    }

    /// <summary>Shows a picture in place of a card until an effect is over.</summary>
    /// <param name="card">The card as it is now.</param>
    /// <param name="pose">Where it is.</param>
    /// <param name="staysThere">Whether the card is still there afterwards.</param>
    /// <param name="effect">The effect that acts on it.</param>
    public CardStandIn Begin(in MatchCard card, in Pose pose, bool staysThere, PlayingEffect effect)
    {
        CardStandIn standIn = TakeFree();
        standIn.Begin(card, pose, follows: staysThere);
        standIn.Effect = effect;
        effect.ShowOn(standIn.Look);
        return standIn;
    }

    public void Step(float stepSeconds, MatchPlaceFinder places)
    {
        foreach (CardStandIn standIn in all)
        {
            if (standIn.Card is not int card)
            {
                continue;
            }

            standIn.Step(stepSeconds, standIn.Follows ? places.FindPose(card) : null);

            if (standIn.IsOver)
            {
                standIn.End();
            }
        }
    }

    public void Draw(Frame frame, float blend, int layer)
    {
        foreach (CardStandIn standIn in all)
        {
            if (standIn.Card is not null)
            {
                standIn.Draw(frame, blend, layer);
            }
        }
    }

    public void EndAll()
    {
        foreach (CardStandIn standIn in all)
        {
            standIn.End();
        }
    }

    public void Dispose()
    {
        foreach (CardStandIn standIn in all)
        {
            standIn.Dispose();
        }
    }

    private CardStandIn TakeFree()
    {
        foreach (CardStandIn standIn in all)
        {
            if (standIn.Card is null)
            {
                return standIn;
            }
        }

        // More cards at once than anybody can look at: the first one is gone a little earlier.
        all[0].End();
        return all[0];
    }
}
