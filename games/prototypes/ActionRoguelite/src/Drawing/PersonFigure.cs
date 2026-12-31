// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Somebody who stands somewhere and never fights: they breathe, turn to whoever comes near, and move their mouth while they talk.</summary>
internal sealed class PersonFigure
{
    private const string Standing = "stand";
    private const string Talking = "talk";

    /// <summary>The parts with this name only show in the moments of talking when the mouth is open.</summary>
    private const string OpenMouth = "open-mouth";

    /// <summary>They look at whoever is nearer than this, in tiles.</summary>
    private const float SeesWithin = 3.2f;

    /// <summary>Two waves together open and close the mouth, so that it does not look like a clock. Both are in turns per second.</summary>
    private const float FirstWave = 3.7f;
    private const float SecondWave = 2.3f;

    private readonly FigureEntry entry;
    private readonly FigureActor actor;
    private readonly FigureLook look = new();
    private float secondsOfTalk;

    /// <param name="entry">How they look.</param>
    /// <param name="model">Their figure with its movements.</param>
    /// <param name="startsAt">The part of the first movement that is skipped, so that two who stand together do not breathe as one.</param>
    public PersonFigure(FigureEntry entry, FigureModel model, float startsAt)
    {
        this.entry = entry;
        actor = new FigureActor(model, Standing, Vector3.Zero, Vector2.UnitY, entry.Height, startsAt);
    }

    /// <summary>Whether the mouth is open now.</summary>
    public bool IsMouthOpen => actor.Chosen.Contains(OpenMouth);

    /// <summary>Whether they talk now.</summary>
    public bool IsTalking => actor.Player.Playing == Talking;

    /// <summary>Where they look, on the map.</summary>
    /// <param name="place">Where they stand.</param>
    /// <param name="visitor">Where somebody is at whom they could look.</param>
    /// <param name="toViewer">Where the viewer is. They look there while nobody is near.</param>
    public static Vector2 FindHeading(Vector2 place, Vector2 visitor, Vector2 toViewer)
    {
        Vector2 way = visitor - place;
        float length = way.Length();
        return length is > 0.01f and < SeesWithin ? way / length : toViewer;
    }

    /// <summary>Plays one step.</summary>
    /// <param name="place">Where they stand, on the map.</param>
    /// <param name="visitor">Where somebody is at whom they could look.</param>
    /// <param name="toViewer">Where the viewer is, as a direction on the map.</param>
    /// <param name="isTalking">Whether they say something.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(Vector2 place, Vector2 visitor, Vector2 toViewer, bool isTalking, float seconds)
    {
        actor.Player.Play(isTalking ? Talking : Standing);
        secondsOfTalk = isTalking ? secondsOfTalk + seconds : 0f;
        float opening = MathF.Sin(secondsOfTalk * FirstWave * MathF.Tau) + MathF.Sin(secondsOfTalk * SecondWave * MathF.Tau);
        actor.Chosen.Clear();

        if (opening > 0f)
        {
            actor.Chosen.Add(OpenMouth);
        }

        actor.Step(RoomShapes.ToWorld(place), RoomShapes.ToGround(FindHeading(place, visitor, toViewer)), seconds);
    }

    /// <summary>Draws them.</summary>
    /// <param name="drawing">The picture.</param>
    /// <param name="painter">What draws all figures.</param>
    /// <param name="place">Where they stand, on the map.</param>
    public void Draw(in FigureDrawing drawing, FigurePainter painter, Vector2 place)
    {
        painter.Draw(drawing, actor, look, entry, RoomShapes.ToWorld(place));
    }
}
