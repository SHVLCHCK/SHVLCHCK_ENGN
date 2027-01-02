// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.PixelArt.Side.Files;

namespace Shvlchck.PixelArt.Side.Puppets;

/// <summary>Goes through a movement picture by picture, so that hair and shovel can swing behind.</summary>
internal sealed class PuppetPlayer(PuppetFile puppet, IReadOnlyDictionary<string, Motion> motions)
{
    private SwingingShovel? shovel;
    private SwingingHair[] hair = [];

    /// <summary>Works out all pictures of a movement.</summary>
    public IReadOnlyList<PosedPicture> Play(string name)
    {
        shovel = null;

        // What comes before is played too, but only for the swinging.
        foreach (string earlier in EarlierMotions.Find(name, motion => motions[motion].File))
        {
            _ = PlayOnce(motions[earlier]);
        }

        return PlayOnce(motions[name]);
    }

    private List<PosedPicture> PlayOnce(Motion motion)
    {
        List<PosedPicture> pictures = [];

        for (int frame = 0; frame < motion.File.Frames; frame++)
        {
            if (frame > 0 && motion.IsMirrored(frame) != motion.IsMirrored(frame - 1))
            {
                shovel?.Mirror();
                Array.ForEach(hair, part => part.Mirror());
            }

            pictures.Add(PoseFrame(motion, frame));
        }

        return pictures;
    }

    private PosedPicture PoseFrame(Motion motion, int frame)
    {
        Pose pose = motion.GetPose(frame);
        float seconds = 1f / motion.UsualFramesPerSecond;
        float wantedAngle = pose[PoseChannel.ShovelAngle];
        Skeleton stiff = new(pose, puppet.Bones, puppet.Shovel.Length, wantedAngle);
        Vector2 hand = stiff.Shovel.GetPlace(pose[PoseChannel.NearGripAt]);

        if (shovel is null)
        {
            shovel = new SwingingShovel(puppet.Shovel, wantedAngle, hand);
            hair = [.. puppet.Hair.Select(part => new SwingingHair(part, stiff))];
        }
        else
        {
            shovel.Move(wantedAngle, hand, seconds);
        }

        // A blade in the ground does not swing.
        float angle = float.Lerp(shovel.Angle, wantedAngle, pose[PoseChannel.ShovelIsPlacedByTip]);
        Skeleton skeleton = new(pose, puppet.Bones, puppet.Shovel.Length, angle);
        Vector2 air = new(pose[PoseChannel.AirX] - (motion.File.PixelsPerSecond ?? 0f), pose[PoseChannel.AirY]);

        foreach (SwingingHair part in hair)
        {
            part.Move(skeleton, air, seconds);
        }

        return new PosedPicture(
            skeleton,
            [.. hair.Select(part => (IReadOnlyList<Vector2>)[.. part.Joints])],
            pose[PoseChannel.EyesClosed] > 0.5f,
            motion.IsMirrored(frame));
    }
}
