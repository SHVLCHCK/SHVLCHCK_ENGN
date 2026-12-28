// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A tile with a fine pattern that goes up and down softly, and can turn around on the way.</summary>
internal sealed class LiftGame : Game
{
    private const float LiftedHeight = 3f;

    private readonly SmoothedValue height = new(secondsBehind: 0.15f, stepsPerSecond: 60);

    private Texture? pattern;
    private Mesh? tile;
    private float previousHeight;
    private bool isLifted;

    public float Height => height.Value;

    protected override void Load(GameDevices devices)
    {
        Image picture = DrawPattern();
        pattern = devices.Graphics.CreateTexture(picture, smallerCopies: 4);
        tile = devices.Graphics.CreateMesh(MeshData.CreateBox(new Vector3(2f, 0.1f, 2f)));
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasPressed("move-right"))
        {
            isLifted = !isLifted;
        }

        previousHeight = height.Value;
        height.StepTo(isLifted ? LiftedHeight : 0f);
    }

    protected override void Draw(Frame frame)
    {
        frame.Draw(new MeshInstance(tile!, pattern!)
        {
            Position = new Vector3(0f, float.Lerp(previousHeight, height.Value, frame.Blend), 0f),
        });
    }

    private static Image DrawPattern()
    {
        Image picture = new(64, 64);

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                picture.SetPixel(x, y, (x / 2 + y / 2) % 2 == 0 ? Color.White : new Color(0.2f, 0.3f, 0.6f));
            }
        }

        return picture;
    }
}
