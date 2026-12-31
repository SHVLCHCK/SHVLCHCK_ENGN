// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Fights;

/// <summary>A round place that hurts for a while. A <c>leave</c> part makes one, or a shot that ends.</summary>
/// <remarks>The fight uses the object again for another cloud after this one is gone, so do not keep it beyond the step.</remarks>
public sealed class Cloud
{
    /// <summary>Whom it hurt, and in which of its steps it can hurt them again.</summary>
    private readonly List<(int Number, int StepOfNext)> hurt = [];

    private int step;
    private int stepsToGrow;
    private int stepsToHurt;
    private int stepsBetweenHits;

    internal Cloud()
    {
    }

    /// <summary>Gets a number that no other cloud of this fight ever has.</summary>
    public int Number { get; private set; }

    /// <summary>Gets the kind of cloud, which is its name in the file.</summary>
    public string Name { get; private set; } = "";

    /// <summary>Gets what the file says about it.</summary>
    public CloudSettings Settings { get; private set; } = null!;

    /// <summary>Gets who left it.</summary>
    public Fighter Owner { get; private set; } = null!;

    /// <summary>Gets whom it fights for.</summary>
    public FightSide Side { get; private set; }

    /// <summary>Gets the move that left it, or that sent off the shot that left it.</summary>
    public string Move { get; private set; } = "";

    /// <summary>Gets its middle, in tiles.</summary>
    public Vector2 Place { get; private set; }

    /// <summary>Gets how much of it has grown, from 0 to 1. It hurts only at 1.</summary>
    public float Growth => step >= stepsToGrow ? 1f : (float)step / stepsToGrow;

    /// <summary>Gets how much of the time in which it hurts is left, from 1 to 0, such as for fading out.</summary>
    public float TimeLeft => step <= stepsToGrow ? 1f : 1f - Math.Min((float)(step - stepsToGrow) / Math.Max(stepsToHurt, 1), 1f);

    internal bool IsOver => step > stepsToGrow + stepsToHurt;

    internal void Begin(int number, string name, CloudSettings settings, Fighter owner, string move, Vector2 place, int stepsPerSecond)
    {
        Number = number;
        Name = name;
        Settings = settings;
        Owner = owner;
        Side = owner.Side;
        Move = move;
        Place = place;
        step = 0;
        stepsToGrow = CountSteps(settings.SecondsToGrow);
        stepsToHurt = CountSteps(settings.Seconds);
        stepsBetweenHits = Math.Max(CountSteps(settings.SecondsBetweenHits ?? CloudSettings.UsualSecondsBetweenHits), 1);
        hurt.Clear();

        int CountSteps(float seconds)
        {
            return (int)MathF.Round(seconds * stepsPerSecond);
        }
    }

    internal void GoOn()
    {
        step++;
    }

    /// <summary>Notes that it hurts somebody.</summary>
    /// <returns>False when it hurt them only a moment ago.</returns>
    internal bool NoteHurt(int fighterNumber)
    {
        for (int index = 0; index < hurt.Count; index++)
        {
            if (hurt[index].Number == fighterNumber)
            {
                if (step < hurt[index].StepOfNext)
                {
                    return false;
                }

                hurt[index] = (fighterNumber, step + stepsBetweenHits);
                return true;
            }
        }

        hurt.Add((fighterNumber, step + stepsBetweenHits));
        return true;
    }
}
