// 270101_code
// 261226_documentation
namespace Shvlchck.PixelArt.Side.Puppets;

/// <summary>How the puppet stands in one picture.</summary>
internal sealed class Pose
{
    private readonly float[] values = new float[Enum.GetValues<PoseChannel>().Length];

    public float this[PoseChannel channel]
    {
        get => values[(int)channel];
        set => values[(int)channel] = value;
    }
}
