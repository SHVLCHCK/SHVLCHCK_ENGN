// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Animation;

namespace Shvlchck.MapViews;

/// <summary>
/// Knows which picture of one figure shows on a map that is seen from above. It only follows what the figure does, so no animation can delay the rules or the controls.
/// </summary>
public sealed class MapFigureMotion
{
    /// <summary>A figure turns halfway around in this time.</summary>
    private const float SecondsToTurnAround = 0.15f;

    private readonly MapFigureAnimations animations;
    private readonly AnimationPlayer[] players;
    private readonly float sidesPerStep;
    private float side;

    /// <summary>Creates the motion of one figure, which looks down at first.</summary>
    /// <param name="animations">The animations of its kind.</param>
    /// <param name="movement">What it does at first.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    public MapFigureMotion(MapFigureAnimations animations, string movement, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(animations);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);

        this.animations = animations;
        Movement = movement;
        string name = animations.Find(movement, 0).Name;
        Sheet = animations.Find(movement, 0).Sheet;
        players = [.. animations.Sheets.Select((sheet, index) => new AnimationPlayer(sheet, index == Sheet ? name : sheet.Names[0], stepsPerSecond))];
        sidesPerStep = MapFigureAnimations.SideCount / 2f / (SecondsToTurnAround * stepsPerSecond);
    }

    /// <summary>Gets which of the sheets has the picture that shows.</summary>
    public int Sheet { get; private set; }

    /// <summary>Gets what the figure does.</summary>
    public string Movement { get; private set; }

    /// <summary>Gives the place of the picture in the sheet.</summary>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public int GetCell(float blend)
    {
        return players[Sheet].GetCellBetweenSteps(blend);
    }

    /// <summary>Begins anew, for somebody else who looks to another side.</summary>
    /// <param name="firstMovement">What it does at first.</param>
    /// <param name="look">Where it looks. Y points up.</param>
    public void Restart(string firstMovement, Vector2 look)
    {
        side = MapFigureAnimations.FindSide(look);
        Play(firstMovement, frame: 0);
    }

    /// <summary>Follows one step.</summary>
    /// <param name="nextMovement">What the figure does.</param>
    /// <param name="look">Where it looks. Zero is where it looked before.</param>
    /// <param name="way">How far it went over the ground, in tiles.</param>
    /// <param name="progress">How much of the movement is over, or null for one that goes on at its own speed.</param>
    public void Step(string nextMovement, Vector2 look, float way, float? progress = null)
    {
        if (look != Vector2.Zero)
        {
            TurnToward(MapFigureAnimations.FindSide(look));
        }

        (int sheet, string name) = animations.Find(nextMovement, NearestSide);

        // An animation that repeats goes on at its own speed, however long the movement is.
        if (progress is float share && !animations.Sheets[sheet][name].Repeats)
        {
            int frames = animations.Sheets[sheet][name].FrameCount;
            Play(nextMovement, Math.Min((int)(share * frames), frames - 1));
        }
        else if (nextMovement != Movement)
        {
            Play(nextMovement, frame: 0);
        }
        else
        {
            players[Sheet].ContinueAs(name);
        }

        players[Sheet].Step(way);
    }

    private int NearestSide => (int)MathF.Round(side) % MapFigureAnimations.SideCount;

    private void Play(string next, int frame)
    {
        Movement = next;
        (Sheet, string name) = animations.Find(next, NearestSide);
        players[Sheet].Play(name, frame);
    }

    /// <summary>Turns the shorter way around.</summary>
    private void TurnToward(float wanted)
    {
        const float HalfWay = MapFigureAnimations.SideCount / 2f;
        float left = wanted - side;
        left -= MathF.Floor((left + HalfWay) / MapFigureAnimations.SideCount) * MapFigureAnimations.SideCount;
        side += Math.Clamp(left, -sidesPerStep, sidesPerStep);
        side -= MathF.Floor(side / MapFigureAnimations.SideCount) * MapFigureAnimations.SideCount;
    }
}
