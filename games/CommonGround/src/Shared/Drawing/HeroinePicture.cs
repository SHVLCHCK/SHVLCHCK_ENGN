// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>How the heroine looks when she is seen from above.</summary>
internal sealed record HeroineLook
{
    [DataValue("Her pictures and her shadow.")]
    public required FigureLook Figure { get; init; }

    [DataValue("From which speed on she runs instead of walking, in tiles per second.", Minimum = 0, Maximum = 100)]
    public required float RunsFrom { get; init; }

    [DataValue("How long she is white after a hit.", Minimum = 0, Maximum = 2)]
    public required float SecondsOfWhite { get; init; }

    [DataValue("How long she is pale and then not, while nothing can hit her after a hit.", Minimum = 0.02, Maximum = 1)]
    public required float SecondsOfBlink { get; init; }

    [DataValue("How much of her is seen while she is pale, from 0 to 1.", Minimum = 0, Maximum = 1)]
    public required float OpacityOfBlink { get; init; }
}

/// <summary>Draws the heroine from above. Each of her moves needs an animation with its name.</summary>
internal sealed class HeroinePicture : IDisposable
{
    private const string Stand = "stand";
    private const string Walk = "walk";
    private const string Run = "run";
    private const string Hurt = "hurt";
    private const string Beaten = "beaten";

    /// <summary>Somebody who goes slower than this stands, in tiles per second.</summary>
    private const float SlowestWalk = 0.4f;

    private readonly HeroineLook look;
    private readonly int stepsPerSecond;
    private readonly FigurePicture picture;
    private readonly FigureMotion motion;

    /// <summary>How long each of her moves is.</summary>
    private readonly Dictionary<string, float> secondsOfMoves;

    /// <param name="tools">What a corner gets from the game.</param>
    /// <param name="look">How she looks.</param>
    /// <param name="moves">The file with her moves.</param>
    /// <param name="names">The names of her moves.</param>
    public HeroinePicture(CornerTools tools, HeroineLook look, MovesFile moves, params IReadOnlyList<string> names)
    {
        this.look = look;
        stepsPerSecond = tools.StepsPerSecond;
        FigureAnimations animations = new(tools.Data, look.Figure.Animations, [Stand, Walk, Run, Hurt, Beaten, .. names]);
        picture = new FigurePicture(animations, look.Figure, tools.Graphics);
        motion = new FigureMotion(animations, Stand, stepsPerSecond);
        secondsOfMoves = names.ToDictionary(name => name, name => moves.GetMove(name).Sum(part => part.Seconds));
    }

    /// <summary>Lets her stand, for a fight that begins again.</summary>
    public void Restart(Fighter heroine)
    {
        motion.Restart(Stand, heroine.Aim);
    }

    /// <summary>Follows one step.</summary>
    public void Step(Fighter heroine)
    {
        float way = Vector2.Distance(heroine.PreviousFeet, heroine.Feet);
        float speed = way * stepsPerSecond;

        if (heroine.IsBeaten || heroine.IsDazed)
        {
            motion.Step(heroine.IsBeaten ? Beaten : Hurt, heroine.Aim, way);
        }
        else if (heroine.Move is string move)
        {
            motion.Step(move, heroine.Aim, way, heroine.SecondsInMove / secondsOfMoves[move]);
        }
        else
        {
            motion.Step(speed >= look.RunsFrom ? Run : speed > SlowestWalk ? Walk : Stand, heroine.Aim, way);
        }
    }

    /// <summary>Draws her. She blinks for as long as nothing can hit her after a hit.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="heroine">What the rules know about her.</param>
    /// <param name="ground">The point on the ground between her feet, in tiles.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, Fighter heroine, Vector2 ground, float blend)
    {
        bool isPale = heroine.IsSafeAfterHit && !heroine.IsBeaten && heroine.SecondsSinceHit % (2f * look.SecondsOfBlink) >= look.SecondsOfBlink;
        picture.Draw(
            frame,
            motion,
            ground,
            blend,
            isWhite: heroine.SecondsSinceHit < look.SecondsOfWhite,
            opacity: isPale ? look.OpacityOfBlink : 1f);
    }

    public void Dispose()
    {
        picture.Dispose();
    }
}
