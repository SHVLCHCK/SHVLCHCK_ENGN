// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Games.CommonGround.Shared.Drawing;

/// <summary>What somebody who is seen from the side can do in a picture.</summary>
internal enum SidePose
{
    Stand,
    Walk,
    Run,
    Turn,
    Crouch,
    Rise,
    Fall,
    Land,
    Fly,
    Warn,
    Attack,
    Rest,
    Dazed,
    Beaten,
}

/// <summary>What covers what behind the warnings and shots, which have the layers of <see cref="DrawLayer"/>.</summary>
internal static class SideLayer
{
    public const int Background = -4;
    public const int Ground = -3;
    public const int Edges = -2;
    public const int Things = -1;
}

/// <summary>How one kind of figure looks.</summary>
internal sealed record SideFigureLook
{
    [DataValue("The file with its animations. In all of them it looks to the right.", FileExtension = ".json")]
    public required string Animations { get; init; }

    [DataValue(
        "The name of the animation for each thing that it does: stand, walk, run, turn, crouch, rise, fall, land, fly, warn, attack, rest, dazed "
            + "and beaten. For one without an animation, the picture before stays.")]
    public required IReadOnlyDictionary<string, string> Poses { get; init; }

    [DataValue(
        "How far its pictures are moved up, in tiles, such as for one that is drawn from above and stands a little below its feet. Leave it out "
            + "for not at all.",
        Minimum = -5,
        Maximum = 5)]
    public float? TilesUp { get; init; }
}

/// <summary>The pictures of one kind of figure on the graphics card.</summary>
internal sealed class SidePictures : IDisposable
{
    private readonly AnimationSheet sheet;
    private readonly Vector2 shift;
    private readonly AnimationPicture picture;
    private readonly string?[] names = new string?[Enum.GetValues<SidePose>().Length];

    /// <exception cref="ShvlchckException">Thrown when an animation is missing or a name is no pose.</exception>
    public SidePictures(CornerTools tools, SideFigureLook look)
    {
        shift = new Vector2(0f, look.TilesUp ?? 0f);
        sheet = AnimationSheet.Load(tools.Data, look.Animations, [.. look.Poses.Values]);
        picture = new AnimationPicture(sheet, tools.Graphics);

        foreach ((string pose, string animation) in look.Poses)
        {
            names[(int)(Enum.TryParse(pose, ignoreCase: true, out SidePose known)
                ? known
                : throw DataMistake.In(look.Animations, $"Its poses cannot have one with the name '{pose}'."))] = animation;
        }
    }

    public string? GetName(SidePose pose)
    {
        return names[(int)pose];
    }

    public AnimationPlayer CreatePlayer(int stepsPerSecond)
    {
        return new AnimationPlayer(sheet, names.First(name => name is not null)!, stepsPerSecond);
    }

    public void Draw(Frame frame, SideFigure figure, Vector2 feet, float blend, bool facesRight = true, float opacity = 1f)
    {
        frame.Draw(picture.CreateSprite(figure.GetCell(blend), feet + shift, isMirrored: !facesRight) with
        {
            Layer = DrawLayer.Standing,
            Tint = Color.White with { Alpha = opacity },
        });
    }

    public void Dispose()
    {
        picture.Dispose();
    }
}

/// <summary>Knows which picture of one figure shows. It only follows what the figure does.</summary>
internal sealed class SideFigure(SidePictures pictures, int stepsPerSecond)
{
    private readonly AnimationPlayer player = pictures.CreatePlayer(stepsPerSecond);
    private SidePose? shown;

    public int GetCell(float blend)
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
