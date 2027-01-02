// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.MapViews;

/// <summary>What somebody who is seen from the side can do in a picture.</summary>
public enum SidePose
{
    /// <summary>It stands.</summary>
    Stand,

    /// <summary>It walks.</summary>
    Walk,

    /// <summary>It runs.</summary>
    Run,

    /// <summary>It turns around.</summary>
    Turn,

    /// <summary>It gets ready to jump.</summary>
    Crouch,

    /// <summary>It rises in the air.</summary>
    Rise,

    /// <summary>It falls.</summary>
    Fall,

    /// <summary>It has just landed.</summary>
    Land,

    /// <summary>It flies.</summary>
    Fly,

    /// <summary>It warns of an attack.</summary>
    Warn,

    /// <summary>It attacks.</summary>
    Attack,

    /// <summary>It rests after an attack.</summary>
    Rest,

    /// <summary>It is dazed.</summary>
    Dazed,

    /// <summary>It is beaten.</summary>
    Beaten,
}

/// <summary>How one kind of figure looks.</summary>
public sealed record SideFigureLook
{
    /// <summary>Gets the file with its animations.</summary>
    [DataValue("The file with its animations. In all of them it looks to the right.", FileExtension = ".json")]
    public required string Animations { get; init; }

    /// <summary>Gets the name of the animation for each pose.</summary>
    [DataValue(
        "The name of the animation for each thing that it does: stand, walk, run, turn, crouch, rise, fall, land, fly, warn, attack, rest, dazed "
            + "and beaten. For one without an animation, the picture before stays.")]
    public required IReadOnlyDictionary<string, string> Poses { get; init; }

    /// <summary>Gets how far its pictures are moved up, in tiles.</summary>
    [DataValue(
        "How far its pictures are moved up, in tiles, such as for one that is drawn from above and stands a little below its feet. Leave it out "
            + "for not at all.",
        Minimum = -5,
        Maximum = 5)]
    public float? TilesUp { get; init; }
}

/// <summary>The pictures of one kind of figure on the graphics card. Dispose it to free them.</summary>
public sealed class SideFigurePicture : IDisposable
{
    private readonly AnimationSheet sheet;
    private readonly Vector2 shift;
    private readonly AnimationPicture picture;
    private readonly string?[] names = new string?[Enum.GetValues<SidePose>().Length];

    /// <summary>Loads the pictures.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="look">How the figure looks.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <exception cref="ShvlchckException">Thrown when an animation is missing or a name is no pose.</exception>
    public SideFigurePicture(GameData data, SideFigureLook look, GraphicsDevice graphics)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(graphics);

        shift = new Vector2(0f, look.TilesUp ?? 0f);
        sheet = AnimationSheet.Load(data, look.Animations, [.. look.Poses.Values]);
        picture = new AnimationPicture(sheet, graphics);

        foreach ((string pose, string animation) in look.Poses)
        {
            names[(int)(Enum.TryParse(pose, ignoreCase: true, out SidePose known)
                ? known
                : throw MapViewErrorCodes.CreateError(
                    look.Animations, $"Its poses cannot have one with the name '{pose}'. Use one of these: {string.Join(", ", Enum.GetNames<SidePose>())}."))] = animation;
        }
    }

    /// <summary>Gives the name of the animation of a pose, or null when it has none.</summary>
    /// <param name="pose">The pose.</param>
    public string? GetName(SidePose pose)
    {
        return names[(int)pose];
    }

    internal AnimationPlayer CreatePlayer(int stepsPerSecond)
    {
        return new AnimationPlayer(sheet, names.First(name => name is not null)!, stepsPerSecond);
    }

    /// <summary>Draws a figure.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="figure">The figure, which knows its picture.</param>
    /// <param name="feet">Where its feet are, in tiles.</param>
    /// <param name="blend">How far the time is between two steps, which is <see cref="Frame.Blend"/>.</param>
    /// <param name="facesRight">Whether it looks to the right.</param>
    /// <param name="opacity">How solid it is, from 0 to 1.</param>
    public void Draw(Frame frame, SideFigureMotion figure, Vector2 feet, float blend, bool facesRight = true, float opacity = 1f)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(figure);

        frame.Draw(picture.CreateSprite(figure.GetCell(blend), feet + shift, isMirrored: !facesRight) with
        {
            Layer = MapLayers.Standing,
            Tint = Color.White with { Alpha = opacity },
        });
    }

    /// <summary>Frees the pictures.</summary>
    public void Dispose()
    {
        picture.Dispose();
    }
}

/// <summary>Knows which picture of one figure shows. It only follows what the figure does.</summary>
/// <param name="pictures">The pictures of its kind.</param>
/// <param name="stepsPerSecond">How many steps the game makes in a second.</param>
public sealed class SideFigureMotion(SideFigurePicture pictures, int stepsPerSecond)
{
    private readonly SideFigurePicture pictures = pictures ?? throw new ArgumentNullException(nameof(pictures));
    private readonly AnimationPlayer player = pictures.CreatePlayer(stepsPerSecond);
    private SidePose? shown;

    internal int GetCell(float blend)
    {
        return player.GetCellBetweenSteps(blend);
    }

    /// <summary>Follows one step.</summary>
    /// <param name="pose">What the figure does.</param>
    /// <param name="way">How far it went, in tiles.</param>
    /// <param name="progress">How much of it is over, or null for something that goes on at its own speed.</param>
    public void Step(SidePose pose, float way, float? progress = null)
    {
        if (pictures.GetName(pose) is string name)
        {
            if (pose != shown)
            {
                player.Play(name);
            }

            if (progress is float share)
            {
                int frames = player.Animation.FrameCount;
                player.Play(name, Math.Min((int)(share * frames), frames - 1));
            }

            shown = pose;
        }

        player.Step(way);
    }
}
