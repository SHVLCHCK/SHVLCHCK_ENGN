// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

[Collection(SavedPicture.CollectionName)]
public sealed class StandingPictureTests
{
    /// <summary>
    /// A white square stays about as high as it is wide, from three heights of the camera. Its upper end is nearer to the camera and so a little
    /// broader, which is why the camera has a narrow view here, as the guide says.
    /// </summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(38f)]
    [InlineData(62f)]
    public void ASquareStaysASquareFromAbove(float degreesDown)
    {
        (int width, int height) = MeasureWhite(SavedPicture.Draw(() => DrawSquare(degreesDown)));

        Assert.InRange(width, 78, 100);
        Assert.InRange(height, width * 0.92f, width * 1.08f);
    }

    private static Image DrawSquare(float degreesDown)
    {
        using GameData data = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "games/prototypes/Starter/src/data"));
        using HeadlessGame<SquareOnGroundGame> game = HeadlessGame.Start(
            _ => new SquareOnGroundGame(degreesDown), canTakeScreenshots: true, screenSize: new ScreenSize(400, 400), data: data);
        game.Play("wait 1 step");
        return game.TakeScreenshot();
    }

    /// <summary>Gives the width and the height of everything white, in pixels.</summary>
    private static (int Width, int Height) MeasureWhite(Image picture)
    {
        List<int> columns = [];
        List<int> rows = [];
        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                if (picture.GetPixel(x, y).Red > 0.5f)
                {
                    columns.Add(x);
                    rows.Add(y);
                }
            }
        }

        Assert.NotEmpty(columns);
        return (columns.Max() - columns.Min() + 1, rows.Max() - rows.Min() + 1);
    }

    private sealed class SquareOnGroundGame(float degreesDown) : Game
    {
        private readonly Camera camera = new()
        {
            View = CameraView.Perspective,
            ViewHeight = 10f,
            FieldOfView = float.DegreesToRadians(28f),
            Rotation = Quaternion.CreateFromYawPitchRoll(0f, -float.DegreesToRadians(degreesDown), 0f),
        };

        private SpriteSheet? white;

        protected override void Load(GameDevices devices)
        {
            Image pixel = new(1, 1);
            pixel.SetPixel(0, 0, Color.White);
            white = new SpriteSheet(devices.Graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
        }

        protected override void Update(StepTime time, InputState input)
        {
        }

        protected override void Draw(Frame frame)
        {
            frame.Clear(Color.Black);
            frame.UseCamera(camera);
            StandingPicture.Draw(frame, camera, white!, Vector3.Zero, new Vector2(2f));
        }
    }
}
