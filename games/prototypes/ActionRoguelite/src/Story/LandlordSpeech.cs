// 261231_code
// 261231_documentation
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Halls;

namespace Shvlchck.Games.ActionRoguelite.Story;

/// <summary>What the Landlord says while she fights him. It only watches the fight and never stops it.</summary>
/// <param name="hall">His words.</param>
internal sealed class LandlordSpeech(StoryHall hall)
{
    private LandlordFight? watched;
    private int stage;
    private bool wasOver;
    private float secondsLeft;
    private string? words;

    /// <summary>What he says now, or null.</summary>
    public string? Words => secondsLeft > 0f ? words : null;

    /// <summary>Counts up with each thing that he begins to say.</summary>
    public int Begun { get; private set; }

    /// <summary>Plays one step.</summary>
    /// <param name="fight">The fight in the room, or null when he is not there.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(LandlordFight? fight, float seconds)
    {
        secondsLeft = MathF.Max(secondsLeft - seconds, 0f);

        if (fight is null)
        {
            watched = null;
            secondsLeft = 0f;
            return;
        }

        if (watched != fight)
        {
            (watched, stage, wasOver) = (fight, fight.Stage, fight.IsOver);
            secondsLeft = 0f;

            // A fight that is already over when he is first seen has nothing to begin.
            if (!fight.IsOver)
            {
                Say(hall.Begins);
            }
        }
        else if (fight.IsOver && !wasOver)
        {
            wasOver = true;
            Say(hall.Beaten);
        }
        else if (!fight.IsOver && fight.Stage > stage)
        {
            stage = fight.Stage;

            if (stage <= hall.Stages.Count)
            {
                Say(hall.Stages[stage - 1]);
            }
        }
    }

    private void Say(string said)
    {
        words = said;
        secondsLeft = hall.Seconds;
        Begun++;
    }
}
