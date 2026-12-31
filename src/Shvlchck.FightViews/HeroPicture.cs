// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Graphics;
using Shvlchck.MapViews;

namespace Shvlchck.FightViews;

/// <summary>Draws a hero who is seen from above. Dispose it to free the pictures.</summary>
/// <remarks>The animations are <c>stand</c>, <c>walk</c>, <c>run</c>, <c>hurt</c>, <c>beaten</c>, and one for each move with its name.</remarks>
public sealed class HeroPicture : IDisposable
{
    private const string Stand = "stand";
    private const string Walk = "walk";
    private const string Run = "run";
    private const string Hurt = "hurt";
    private const string Beaten = "beaten";

    /// <summary>Somebody who goes slower than this stands, in tiles per second.</summary>
    private const float SlowestWalk = 0.4f;

    private readonly HeroLook look;
    private readonly int stepsPerSecond;
    private readonly MapFigurePicture picture;
    private readonly MapFigureMotion motion;

    /// <summary>How long each of the moves is.</summary>
    private readonly Dictionary<string, float> secondsOfMoves;

    /// <summary>Loads the pictures.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="look">How the hero looks.</param>
    /// <param name="moves">The file with the moves.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="stepsPerSecond">How many steps the game makes in a second.</param>
    /// <param name="names">The names of the moves.</param>
    /// <exception cref="ShvlchckException">Thrown when a picture or an animation is missing.</exception>
    public HeroPicture(
        GameData data, HeroLook look, MovesFile moves, GraphicsDevice graphics, int stepsPerSecond, params IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(moves);
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(names);

        this.look = look;
        this.stepsPerSecond = stepsPerSecond;
        MapFigureAnimations animations = new(data, look.Figure.Animations, [Stand, Walk, Run, Hurt, Beaten, .. names]);
        picture = new MapFigurePicture(animations, look.Figure, graphics);
        motion = new MapFigureMotion(animations, Stand, stepsPerSecond);
        secondsOfMoves = names.ToDictionary(name => name, name => moves.GetMove(name).Sum(part => part.Seconds));
    }

    /// <summary>Lets the hero stand, for a fight that begins again.</summary>
    /// <param name="hero">What the rules know about the hero.</param>
    public void Restart(Fighter hero)
    {
        ArgumentNullException.ThrowIfNull(hero);
        motion.Restart(Stand, hero.Aim);
    }

    /// <summary>Follows one step.</summary>
    /// <param name="hero">What the rules know about the hero.</param>
    public void Step(Fighter hero)
    {
        ArgumentNullException.ThrowIfNull(hero);

        float way = Vector2.Distance(hero.PreviousFeet, hero.Feet);
        float speed = way * stepsPerSecond;

        if (hero.IsBeaten || hero.IsDazed)
        {
            motion.Step(hero.IsBeaten ? Beaten : Hurt, hero.Aim, way);
        }
        else if (hero.Move is string move)
        {
            motion.Step(move, hero.Aim, way, hero.SecondsInMove / secondsOfMoves[move]);
        }
        else
        {
            motion.Step(speed >= look.RunsFrom ? Run : speed > SlowestWalk ? Walk : Stand, hero.Aim, way);
        }
    }

    /// <summary>Draws the hero, who blinks for as long as nothing can hit the hero after a hit.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="hero">What the rules know about the hero.</param>
    /// <param name="ground">The point on the ground between the feet, in tiles.</param>
    /// <param name="blend">How far the picture is between the last two steps.</param>
    public void Draw(Frame frame, Fighter hero, Vector2 ground, float blend)
    {
        ArgumentNullException.ThrowIfNull(hero);

        bool isPale = hero.IsSafeAfterHit && !hero.IsBeaten && hero.SecondsSinceHit % (2f * look.SecondsOfBlink) >= look.SecondsOfBlink;
        picture.Draw(
            frame,
            motion,
            ground,
            blend,
            isWhite: hero.SecondsSinceHit < look.SecondsOfWhite,
            opacity: isPale ? look.OpacityOfBlink : 1f);
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        picture.Dispose();
    }
}
