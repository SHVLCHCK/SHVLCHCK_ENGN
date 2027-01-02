// 270101_code
// 270101_documentation
namespace Shvlchck.PixelArt;

/// <summary>Collects the key poses of a movement, and makes a curve for each number of the pose from them.</summary>
/// <typeparam name="TChannel">The enum with the numbers of a pose.</typeparam>
/// <param name="motion">How long the movement is, and whether it repeats.</param>
internal sealed class CurveBuilder<TChannel>(IMotionTiming motion)
    where TChannel : struct, Enum
{
    private readonly Dictionary<TChannel, List<CurveKey>> keysByChannel = [];

    /// <summary>Gives the pose of a picture of another movement as keys for a new one, which then goes on just as fast.</summary>
    /// <param name="curves">The numbers to copy, with their curves in the other movement.</param>
    /// <param name="frame">The picture of the other movement.</param>
    /// <param name="newFrame">The picture of the new movement.</param>
    /// <param name="speedShare">How many pictures the other movement shows while the new one shows one.</param>
    public static Dictionary<TChannel, CurveKey> Copy(
        IEnumerable<KeyValuePair<TChannel, PoseCurve>> curves, float frame, float newFrame, float speedShare)
    {
        return curves.ToDictionary(
            pair => pair.Key, pair => new CurveKey(newFrame, pair.Value.GetValue(frame), Slope: pair.Value.GetSlope(frame) * speedShare));
    }

    /// <summary>Adds a key pose. They have to come in order.</summary>
    /// <param name="frame">Its picture.</param>
    /// <param name="copied">What it copies from another movement.</param>
    /// <param name="named">What it names itself, which counts more than what it copies.</param>
    public void Add(float frame, Dictionary<TChannel, CurveKey> copied, IEnumerable<(TChannel Channel, float Value, bool IsEvenAfter)> named)
    {
        Dictionary<TChannel, CurveKey> keys = new(copied);

        foreach ((TChannel channel, float value, bool isEvenAfter) in named)
        {
            keys[channel] = new CurveKey(frame, value, isEvenAfter);
        }

        foreach ((TChannel channel, CurveKey key) in keys)
        {
            keysByChannel.TryAdd(channel, []);
            keysByChannel[channel].Add(key);
        }
    }

    /// <summary>Lets a number do the same as another one some pictures later, such as the second leg of somebody who walks.</summary>
    /// <param name="leader">The one that has keys. Without any, nothing follows it.</param>
    /// <param name="follower">The one that follows. It loses its own keys.</param>
    /// <param name="frames">How many pictures later.</param>
    public void LetFollow(TChannel leader, TChannel follower, int frames)
    {
        if (keysByChannel.TryGetValue(leader, out List<CurveKey>? keys))
        {
            keysByChannel[follower] =
                [.. keys.Select(key => key with { Frame = (key.Frame + frames) % motion.Frames }).OrderBy(key => key.Frame)];
        }
    }

    /// <summary>Makes the curves of all numbers that some key pose names or copies.</summary>
    public Dictionary<TChannel, PoseCurve> Build()
    {
        float? loopFrames = motion.Repeats ? motion.Frames : null;
        return keysByChannel.ToDictionary(pair => pair.Key, pair => new PoseCurve(pair.Value, loopFrames));
    }
}
