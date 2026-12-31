// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.JointedFigures;

/// <summary>
/// Helps a program that draws the pictures of a <see cref="JointedFigureFile"/>. It says where each picture hangs on the standing figure, and from where
/// a side is seen. The game then chooses among the sides with the same numbers, so that the drawn parts fit together.
/// </summary>
public static class JointedPictures
{
    /// <summary>Finds the joint or the bone on which a picture hangs while the figure stands. The picture is drawn as seen from there.</summary>
    /// <param name="build">How the figure is put together.</param>
    /// <param name="picture">The name of the picture. The first part that shows it without mirroring it counts.</param>
    /// <param name="fileName">The file of the figure, for messages.</param>
    /// <returns>
    /// The place and the turn, in units of the figure. For a part that is turned on its joint, which is drawn by itself, this is 0, 0, 0 without a turn.
    /// </returns>
    /// <exception cref="ShvlchckException">Thrown when no part shows the picture, or when the build has a mistake.</exception>
    public static JointPlace FindHangingPlace(JointedBuild build, string picture, string fileName)
    {
        ArgumentNullException.ThrowIfNull(build);
        FigureSource source = new(fileName);
        FigureSkeleton skeleton = new(build, source);
        JointedPart part = build.Parts.FirstOrDefault(part => part.Picture == picture && part.IsMirrored != true)
            ?? throw source.DescribeMistake("build.parts", $"No part of the build shows the picture '{picture}' without mirroring it.");

        if (part.Turned is not null)
        {
            return new JointPlace(Vector3.Zero, Quaternion.Identity);
        }

        FigureFrames frames = new(skeleton);
        skeleton.Solve(new JointPose[skeleton.JointNames.Count], new Vector3[skeleton.SwingCount], frames);

        if (part.On is not null)
        {
            PlaceInSpace joint = frames.Joints[skeleton.FindJoint(part.On, source, "build.parts")];
            return new JointPlace(joint.Place, joint.Turn);
        }

        if (part.Limb is null || part.Bone is null)
        {
            throw source.DescribeMistake("build.parts", $"The part with the picture '{picture}' needs either 'on' with a joint, or 'limb' and 'bone'.");
        }

        BoneInSpace bone = frames.Bones[skeleton.FindBone(part.Limb, part.Bone.Value, "build.parts")];
        return new JointPlace(bone.Start, bone.Turn);
    }

    /// <summary>Gives the directions of a picture that is drawn from a side, seen from where it hangs.</summary>
    /// <param name="around">Around the part, in degrees: 0 is its front, and 90 its right side.</param>
    /// <param name="above">How far from above, in degrees.</param>
    /// <returns>The directions.</returns>
    public static ViewDirections GetDirections(float around, float above)
    {
        return PartViews.GetDirections(around, above);
    }
}
