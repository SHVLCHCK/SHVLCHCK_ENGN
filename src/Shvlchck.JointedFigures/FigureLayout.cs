// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Graphics;

namespace Shvlchck.JointedFigures;

/// <summary>
/// Lays the pictures of a figure from joint to joint, as somebody sees them who stands at one side of it. It draws nothing by itself. All places are in
/// units of the figure, and those on the picture point right and up from where the figure stands.
/// </summary>
internal sealed class FigureLayout
{
    /// <summary>Above this part of its height, a figure looks as it was drawn. Its feet are where the ground is.</summary>
    private const float HeightOfHips = 0.3f;

    /// <summary>A picture between two joints is made this much shorter or longer to reach both. More would look wrong.</summary>
    private const float ShortestBone = 0.72f;
    private const float LongestBone = 1.3f;

    /// <summary>A bone that points at the viewer has no direction on the picture. Between these parts of its length, the direction counts more and more.</summary>
    private const float NoDirectionBelow = 0.12f;
    private const float WholeDirectionFrom = 0.4f;

    private readonly FigureSkeleton skeleton;
    private readonly Part[] parts;
    private readonly PlacedPart[] placed;
    private readonly ViewDirections front;
    private readonly float pixelsPerUnit;
    private readonly float linePixelsPerUnit;
    private readonly float hipHeight;

    /// <param name="file">The figure.</param>
    /// <param name="skeleton">Its joints.</param>
    /// <param name="source">Its file, for messages.</param>
    /// <exception cref="Core.ShvlchckException">Thrown when a part names something that is missing.</exception>
    public FigureLayout(JointedFigureFile file, FigureSkeleton skeleton, FigureSource source)
    {
        this.skeleton = skeleton;
        pixelsPerUnit = file.PixelsPerUnit;
        linePixelsPerUnit = file.PixelsPerUnit / (file.DarkShapesSmaller ?? 1);
        hipHeight = file.Height * HeightOfHips;
        front = PartViews.GetDirections(0f, file.DegreesFromAbove);
        Dictionary<string, PartViews> pictures = file.Pictures.ToDictionary(pair => pair.Key, pair => new PartViews(pair.Value, pair.Key, source));
        parts = [.. file.Build.Parts.Select((entry, number) => CreatePart(entry, pictures, source, $"build.parts[{number}]"))];
        placed = new PlacedPart[parts.Length];
    }

    /// <summary>How many parts a figure has at most.</summary>
    public int MostParts => parts.Length;

    /// <summary>Lays out all parts, those farthest from the viewer first.</summary>
    /// <param name="frames">Where the joints and bones are.</param>
    /// <param name="degrees">How far the figure is turned: 0 looks at the viewer, and 90 to the right side of the picture.</param>
    /// <param name="groundSlant">
    /// How far down on the picture something goes that comes 1 nearer to the viewer on the ground. It is 0 for a view along the ground, and 1 from above.
    /// </param>
    /// <param name="chosen">What the figure holds and wears, for the parts that are only drawn with it.</param>
    /// <returns>The parts. They are only right until the next call.</returns>
    public ReadOnlySpan<PlacedPart> Lay(FigureFrames frames, float degrees, float groundSlant, HashSet<string> chosen)
    {
        ViewDirections seen = front.TurnAround(float.DegreesToRadians(degrees));
        PictureOfFigure picture = new(seen, front.Toward.Y, groundSlant, hipHeight);
        int count = 0;

        foreach (ref readonly Part part in parts.AsSpan())
        {
            if (part.OnlyWith is not null && !chosen.Contains(part.OnlyWith))
            {
                continue;
            }

            Insert(part.Bone < 0 ? PlaceOnJoint(part, frames, picture) : PlaceOnBone(part, frames, picture), count);
            count++;
        }

        return placed.AsSpan(0, count);
    }

    /// <summary>Finds where a place of the figure is on the picture, to the right and up from where it stands, and how near it is to the viewer.</summary>
    /// <param name="place">The place, in space.</param>
    /// <param name="degrees">How far the figure is turned, as in <see cref="Lay"/>.</param>
    /// <param name="groundSlant">How far down something goes that comes nearer, as in <see cref="Lay"/>.</param>
    public (Vector2 OnPicture, float Nearness) Find(Vector3 place, float degrees, float groundSlant)
    {
        PictureOfFigure picture = new(front.TurnAround(float.DegreesToRadians(degrees)), front.Toward.Y, groundSlant, hipHeight);
        return (picture.Find(place), picture.GetNearness(place));
    }

    /// <summary>Puts a part behind all that are nearer to the viewer. Parts that are equally near stay in the order of the file.</summary>
    private void Insert(in PlacedPart part, int count)
    {
        int index = count;

        while (index > 0 && placed[index - 1].Nearness > part.Nearness)
        {
            placed[index] = placed[index - 1];
            index--;
        }

        placed[index] = part;
    }

    private PlacedPart PlaceOnJoint(in Part part, FigureFrames frames, in PictureOfFigure picture)
    {
        PlaceInSpace joint = frames.Joints[part.Joint];
        joint = joint with { Turn = joint.Turn * part.Turned };
        ViewDirections seen = picture.Seen.SeenBy(joint.Turn);
        ChosenView view = part.Views.Choose(seen, part.IsMirrored);
        Vector2 stretch = new(1f / MathF.Sqrt(joint.High), joint.High);
        float turn = view.Turn;

        if (part.IsLong)
        {
            // A tool can have several pictures, such as its handle and its blade. They only fit together when all of them point along the same line.
            Vector2 up = new(seen.Right.Y, seen.Up.Y);
            (turn, float longer) = PointAlong(-up, up.Length(), view);
            stretch.Y *= longer;
        }

        return Create(part, view, picture.Find(joint.Place), turn, stretch, picture.GetNearness(joint.Find(part.Middle)));
    }

    /// <summary>The picture hangs on the upper end of the bone, points to its lower end, and becomes as long as the way between them.</summary>
    private PlacedPart PlaceOnBone(in Part part, FigureFrames frames, in PictureOfFigure picture)
    {
        BoneInSpace bone = frames.Bones[part.Bone];
        ChosenView view = part.Views.Choose(picture.Seen.SeenBy(bone.Turn), part.IsMirrored);
        Vector2 start = picture.Find(bone.Start);
        Vector2 way = picture.Find(bone.End) - start;
        (float turn, float longer) = PointAlong(way, way.Length() / part.BoneLength, view);
        Vector3 middle = bone.Start + Vector3.Transform(part.Middle, bone.Turn);
        return Create(part, view, start, turn, new Vector2(1f, longer), picture.GetNearness(middle));
    }

    /// <summary>Finds how a picture must be turned and stretched, so that its lower end points along a way.</summary>
    /// <param name="way">The way on the picture.</param>
    /// <param name="seenShare">How long the thing looks from here, as a part of its length.</param>
    /// <param name="view">The picture.</param>
    private static (float Turn, float Longer) PointAlong(Vector2 way, float seenShare, in ChosenView view)
    {
        float certainty = Math.Clamp((seenShare - NoDirectionBelow) / (WholeDirectionFrom - NoDirectionBelow), 0f, 1f);
        float turnOfWay = MathF.Atan2(way.X, -way.Y);
        float turn = view.Turn + (MathF.IEEERemainder(turnOfWay - view.Turn, MathF.Tau) * certainty);
        float longer = Math.Clamp(seenShare / MathF.Max(view.Height, 0.001f), ShortestBone, LongestBone);
        return (turn, float.Lerp(1f, longer, certainty));
    }

    private PlacedPart Create(in Part part, in ChosenView view, Vector2 hangsAt, float turn, Vector2 stretch, float nearness)
    {
        return new PlacedPart(
            CreatePiece(view.Inside, pixelsPerUnit, view.IsFlipped, hangsAt, turn, stretch),
            CreatePiece(view.Line, linePixelsPerUnit, view.IsFlipped, hangsAt, turn, stretch),
            nearness + part.Nearer);
    }

    private static PlacedPiece CreatePiece(in PartArea area, float pixels, bool isFlipped, Vector2 hangsAt, float turn, Vector2 stretch)
    {
        Vector2 size = new Vector2(area.Region.Width, area.Region.Height) / pixels;
        Vector2 toMiddle = new Vector2((area.Region.Width / 2f) - area.Hangs.X, area.Hangs.Y - (area.Region.Height / 2f)) / pixels;

        if (isFlipped)
        {
            toMiddle.X = -toMiddle.X;
            size.X = -size.X;
        }

        return new PlacedPiece(area.Region, hangsAt + Vector2.Transform(toMiddle * stretch, Matrix3x2.CreateRotation(turn)), size * stretch, turn);
    }

    private Part CreatePart(JointedPart entry, Dictionary<string, PartViews> pictures, FigureSource source, string path)
    {
        if (!pictures.TryGetValue(entry.Picture, out PartViews? views))
        {
            throw source.DescribeMistake($"{path}.picture", $"There is no picture '{entry.Picture}'. There are: {string.Join(", ", pictures.Keys)}.");
        }

        if (entry.On is null == entry.Limb is null || entry.Limb is null != entry.Bone is null)
        {
            throw source.DescribeMistake(path, $"The part with the picture '{entry.Picture}' needs either 'on' with a joint, or 'limb' and 'bone'.");
        }

        bool isMirrored = entry.IsMirrored == true;
        Vector3 middle = isMirrored ? views.Middle with { Z = -views.Middle.Z } : views.Middle;
        Quaternion turned = entry.Turned is null ? Quaternion.Identity : FigureSpace.Turn(source.ReadPlace(entry.Turned, $"{path}.turned"));
        Part part = new(views, -1, -1, 0f, middle, turned, entry.Turned is not null, isMirrored, entry.OnlyWith, entry.Nearer ?? 0f);

        if (entry.On is not null)
        {
            return part with { Joint = skeleton.FindJoint(entry.On, source, $"{path}.on") };
        }

        int bone = skeleton.FindBone(entry.Limb!, entry.Bone!.Value, $"{path}.limb");
        return part with { Bone = bone, BoneLength = skeleton.GetBoneLength(bone) };
    }

    /// <param name="Views">Its pictures.</param>
    /// <param name="Joint">The joint on which it hangs, or -1.</param>
    /// <param name="Bone">The bone that it follows, or -1.</param>
    /// <param name="BoneLength">How long the bone is while the figure stands.</param>
    /// <param name="Middle">Its middle, seen from where it hangs.</param>
    /// <param name="Turned">How it is turned on the joint.</param>
    /// <param name="IsLong">Whether it is a tool, whose pictures point along its length.</param>
    /// <param name="IsMirrored">Whether it is mirrored.</param>
    /// <param name="OnlyWith">What must be chosen for it to be drawn, or null.</param>
    /// <param name="Nearer">How much nearer to the viewer it counts.</param>
    private readonly record struct Part(
        PartViews Views, int Joint, int Bone, float BoneLength, Vector3 Middle, Quaternion Turned, bool IsLong, bool IsMirrored, string? OnlyWith, float Nearer);

    /// <summary>Brings places in space onto the picture.</summary>
    /// <param name="Seen">From where the figure is seen.</param>
    /// <param name="Slant">How far down something goes that comes 1 nearer, from the hips upward.</param>
    /// <param name="GroundSlant">The same on the ground.</param>
    /// <param name="HipHeight">How high the hips are.</param>
    private readonly record struct PictureOfFigure(ViewDirections Seen, float Slant, float GroundSlant, float HipHeight)
    {
        public Vector2 Find(Vector3 place)
        {
            Vector3 level = Vector3.Normalize(Seen.Toward with { Y = 0f });
            float slant = float.Lerp(GroundSlant, Slant, Math.Clamp(place.Y / HipHeight, 0f, 1f));
            return new Vector2(Vector3.Dot(place, Seen.Right), (place.Y * Seen.Up.Y) - (Vector3.Dot(place, level) * slant));
        }

        public float GetNearness(Vector3 place)
        {
            return Vector3.Dot(place, Seen.Toward);
        }
    }
}

/// <summary>A part in its place on the picture.</summary>
/// <param name="Inside">Its picture.</param>
/// <param name="Line">Its dark shape, which makes the line around the whole figure.</param>
/// <param name="Nearness">How near it is to the viewer.</param>
internal readonly record struct PlacedPart(PlacedPiece Inside, PlacedPiece Line, float Nearness);

/// <summary>A piece of the picture with everything, in its place.</summary>
/// <param name="Region">Which piece it is.</param>
/// <param name="Middle">Where its middle is, to the right and up from where the figure stands.</param>
/// <param name="Size">How large it is. A width below 0 mirrors it.</param>
/// <param name="Turn">How far it is turned, in radians, counterclockwise.</param>
internal readonly record struct PlacedPiece(PixelRegion Region, Vector2 Middle, Vector2 Size, float Turn)
{
    /// <summary>Where its lowest corner is.</summary>
    public float Bottom => Middle.Y - (((MathF.Abs(Size.X) * MathF.Abs(MathF.Sin(Turn))) + (Size.Y * MathF.Abs(MathF.Cos(Turn)))) / 2f);
}
