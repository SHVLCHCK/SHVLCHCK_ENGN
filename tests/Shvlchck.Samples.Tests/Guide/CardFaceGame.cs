// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.CardFaces;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>One large card that turns toward the mouse. Its face is put together from a data file.</summary>
internal sealed class CardFaceGame(GameStart start) : Game
{
    private const float GreatestLean = 0.3f;

    private readonly Camera camera = new() { View = CameraView.Perspective, ViewHeight = 7f };
    private readonly float stepSeconds = 1f / start.Data.ReadGameFile().StepsPerSecond;

    private TextureCache? pictures;
    private LivingPictures? living;
    private CardPainter? painter;
    private CardFace? face;
    private Vector2 mouse;
    private float seconds;

    protected override void Load(GameDevices devices)
    {
        pictures = new TextureCache(devices.Graphics, start.Data);
        living = LivingPictures.Load(start.Data, "living-pictures.json");
        painter = CardPainter.Load(start.Data, "card-faces.json", devices.Graphics);
        face = painter.Create("large", new CardFaceContent("Keeper of the Tide")
        {
            Group = "sea",
            Grade = "rare",
            Rules = "When it is played, draw a card. Your other creatures of the sea have +1 life.",
            Cost = 4,
        });
    }

    protected override void Update(StepTime time, InputState input)
    {
        pictures!.Update();
        living!.Step(stepSeconds);
        seconds += stepSeconds;

        if (input.MousePosition is Vector2 place)
        {
            // From -1 to 1 over the window, with up as a positive number.
            mouse = new Vector2((place.X / input.ScreenSize.Width * 2f) - 1f, 1f - (place.Y / input.ScreenSize.Height * 2f));
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(new Color(0.05f, 0.06f, 0.09f));
        frame.UseCamera(camera);

        Pose upright = CardPainter.StandUp(Vector3.Zero);
        Quaternion lean = Quaternion.CreateFromYawPitchRoll(mouse.X * GreatestLean, -mouse.Y * GreatestLean, 0f);

        painter!.Draw(frame, face!, new CardFaceNow(upright with { Rotation = lean * upright.Rotation }, Width: 4f)
        {
            Picture = pictures!.Find("cave.jpg") is Texture texture ? living!.Create("cave", texture, Vector2.One, look: "sea", shine: "golden") : null,
            Cost = new CardNumber(3, CardNumberState.Better),
            LightPlace = new Vector3(mouse * 4f, 5f),
            Seconds = seconds,
        });
    }
}
