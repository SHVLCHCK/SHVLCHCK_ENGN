// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Two painted pictures that move a little by themselves, as on cards. Each is loaded when it is drawn first.</summary>
internal sealed class LivingPictureGame(GameStart start) : Game
{
    private static readonly Vector2 PictureSize = new(8f, 6f);

    private readonly Camera camera = new() { ViewHeight = 9f };
    private readonly float stepSeconds = 1f / start.Data.ReadGameFile().StepsPerSecond;

    private TextureCache? pictures;
    private LivingPictures? living;

    /// <summary>Whether the player wants less movement.</summary>
    public bool IsCalm { get; set; }

    protected override void Load(GameDevices devices)
    {
        pictures = new TextureCache(devices.Graphics, start.Data);
        living = LivingPictures.Load(start.Data, "living-pictures.json");
    }

    protected override void Update(StepTime time, InputState input)
    {
        pictures!.Update();
        living!.IsCalm = IsCalm;
        living.Step(stepSeconds);
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.05f, 0.06f, 0.09f));
        frame.UseCamera(camera);
        DrawPicture(frame, "cave", new Vector3(-4.2f, 0f, 0f));
        DrawPicture(frame, "island", new Vector3(4.2f, 0f, 0f));
    }

    private void DrawPicture(Frame frame, string name, Vector3 place)
    {
        // It is null for the moment until the picture is there.
        if (pictures!.Find("cave.jpg") is Texture texture)
        {
            frame.Draw(living!.Create(name, texture, PictureSize, look: "sea", shine: "golden") with { Position = place });
        }
    }
}
