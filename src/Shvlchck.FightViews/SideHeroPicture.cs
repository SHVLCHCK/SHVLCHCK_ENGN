// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Fights;
using Shvlchck.Graphics;
using Shvlchck.MapViews;

namespace Shvlchck.FightViews;

/// <summary>Draws a hero who runs, jumps and fights and is seen from the side. Dispose it to free the pictures.</summary>
public sealed class SideHeroPicture : IDisposable
{
    /// <summary>Somebody who goes slower than this stands, in tiles per second.</summary>
    private const float SlowestWalk = 0.4f;

    private readonly SideHeroLook look;
    private readonly SideFigurePicture pictures;
    private readonly int stepsPerSecond;
    private readonly Dictionary<string, float> secondsOfMoves;
    private SideFigureMotion figure;
    private bool isLanding;

    /// <summary>Loads the pictures.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="look">How the hero looks.</param>
    /// <param name="moves">The file with the moves.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="stepsPerSecond">How many steps the game makes in a second.</param>
    /// <param name="names">The names of the moves. All of them show the pose for an attack.</param>
    /// <exception cref="ShvlchckException">Thrown when a picture, an animation or a move is missing.</exception>
    public SideHeroPicture(
        GameData data, SideHeroLook look, MovesFile moves, GraphicsDevice graphics, int stepsPerSecond, params IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(moves);
        ArgumentNullException.ThrowIfNull(names);

        this.look = look;
        this.stepsPerSecond = stepsPerSecond;
        pictures = new SideFigurePicture(data, look.Figure, graphics);
        secondsOfMoves = names.ToDictionary(name => name, name => moves.GetMove(name).Sum(part => part.Seconds));
        figure = new SideFigureMotion(pictures, stepsPerSecond);
    }

    /// <summary>Begins from the start, for a fight that begins again.</summary>
    public void Restart()
    {
        figure = new SideFigureMotion(pictures, stepsPerSecond);
    }

    /// <summary>Follows one step.</summary>
    /// <param name="hero">What the rules know about the hero.</param>
    /// <param name="velocity">The speed, in tiles per second. Above 0, X goes to the right and Y up.</param>
    /// <param name="way">How far the hero walked in this step, in tiles.</param>
    /// <param name="hasLanded">Whether the hero came to the ground in this step.</param>
    public void Step(Fighter hero, Vector2 velocity, float way, bool hasLanded)
    {
        ArgumentNullException.ThrowIfNull(hero);

        float aside = MathF.Abs(velocity.X);
        isLanding = hasLanded || (isLanding && aside <= SlowestWalk);

        if (hero.Move is string move)
        {
            figure.Step(SidePose.Attack, way, hero.SecondsInMove / secondsOfMoves[move]);
            return;
        }

        figure.Step(
            hero switch
            {
                { IsBeaten: true } => SidePose.Beaten,
                { IsDazed: true } => SidePose.Dazed,
                { IsOnGround: false } => velocity.Y > 0f ? SidePose.Rise : SidePose.Fall,
                _ when aside >= look.RunsFrom => SidePose.Run,
                _ when aside > SlowestWalk => SidePose.Walk,
                _ => isLanding ? SidePose.Land : SidePose.Stand,
            },
            way);
    }

    /// <summary>Draws the hero, who blinks for as long as nothing can hit the hero after a hit.</summary>
    /// <param name="frame">The frame. It already uses the camera.</param>
    /// <param name="hero">What the rules know about the hero.</param>
    /// <param name="blend">How far the picture is between the last two steps, which is <see cref="Frame.Blend"/>.</param>
    public void Draw(Frame frame, Fighter hero, float blend)
    {
        ArgumentNullException.ThrowIfNull(hero);

        bool isPale = hero.IsSafeAfterHit && !hero.IsBeaten && hero.SecondsSinceHit % (2f * look.SecondsOfBlink) >= look.SecondsOfBlink;
        float opacity = isPale ? look.OpacityOfBlink : 1f - hero.BeatenProgress;
        pictures.Draw(frame, figure, Vector2.Lerp(hero.PreviousFeet, hero.Feet, blend), blend, facesRight: hero.Aim.X >= 0f, opacity);
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        pictures.Dispose();
    }
}
