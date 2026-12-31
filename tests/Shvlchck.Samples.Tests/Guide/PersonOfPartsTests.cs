// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

[Collection(SavedPicture.CollectionName)]
public sealed class PersonOfPartsTests
{
    private const int ScreenSide = 200;
    private const int BlockSide = 4;

    private static readonly Color BodyInFront = new(0f, 0f, 1f);
    private static readonly Color ArmInFront = new(0f, 1f, 0f);
    private static readonly Color PersonBehind = new(1f, 0f, 0f);

    /// <summary>One person stands just behind another and is drawn later. Nothing of that person may come between the parts of the one in front.</summary>
    [Fact]
    public void TwoPeopleWhoStandCloseDoNotMixTheirParts()
    {
        Image picture = SavedPicture.Draw(DrawTwoPeople);
        Color[] middleRow = [.. Enumerable.Range(0, ScreenSide).Select(x => picture.GetPixel(x, ScreenSide / 2))];

        Assert.Contains(middleRow, color => IsLike(color, BodyInFront));
        Assert.Contains(middleRow, color => IsLike(color, ArmInFront));
        Assert.Contains(middleRow, color => IsLike(color, PersonBehind));
        int firstInFront = Array.FindIndex(middleRow, color => IsLike(color, BodyInFront) || IsLike(color, ArmInFront));
        int lastInFront = Array.FindLastIndex(middleRow, color => IsLike(color, BodyInFront) || IsLike(color, ArmInFront));
        Assert.DoesNotContain(middleRow[firstInFront..lastInFront], color => IsLike(color, PersonBehind));
    }

    private static Image DrawTwoPeople()
    {
        using GameData data = GameData.OpenFolder(Path.Combine(SavedSchema.FindRepository(), "games/prototypes/Starter/src/data"));
        using HeadlessGame<TwoPeopleGame> game = HeadlessGame.Start(
            _ => new TwoPeopleGame(), canTakeScreenshots: true, screenSize: new ScreenSize(ScreenSide, ScreenSide), data: data);
        game.Play("wait 1 step");
        return game.TakeScreenshot();
    }

    private static bool IsLike(Color color, Color expected)
    {
        return MathF.Abs(color.Red - expected.Red) + MathF.Abs(color.Green - expected.Green) + MathF.Abs(color.Blue - expected.Blue) < 0.3f;
    }

    private sealed class TwoPeopleGame : Game
    {
        private readonly Camera camera = new()
        {
            View = CameraView.Perspective,
            ViewHeight = 6f,
            Target = new Vector3(0f, 1f, 0f),
            FieldOfView = float.DegreesToRadians(28f),
            Rotation = Quaternion.CreateFromYawPitchRoll(0f, -float.DegreesToRadians(50f), 0f),
        };

        private SpriteSheet? pictures;

        protected override void Load(GameDevices devices)
        {
            Color[] colors = [BodyInFront, ArmInFront, PersonBehind];
            Image blocks = new(colors.Length * BlockSide, BlockSide);

            for (int y = 0; y < blocks.Height; y++)
            {
                for (int x = 0; x < blocks.Width; x++)
                {
                    blocks.SetPixel(x, y, colors[x / BlockSide]);
                }
            }

            pictures = new SpriteSheet(devices.Graphics.CreateTexture(blocks), pixelsPerUnit: 1f);
        }

        protected override void Update(StepTime time, InputState input)
        {
        }

        protected override void Draw(Frame frame)
        {
            frame.Clear(Color.Black);
            frame.UseCamera(camera);
            PersonOfParts.Draw(frame, camera, pictures!, Vector3.Zero, CreatePerson(body: 0, arm: 1));
            PersonOfParts.Draw(frame, camera, pictures!, new Vector3(0.6f, 0f, -0.1f), CreatePerson(body: 2, arm: 2));
        }

        private static PersonPart[] CreatePerson(int body, int arm)
        {
            return
            [
                new PersonPart(FindBlock(body), new Vector2(0f, 1f), new Vector2(1f, 2f), 0f),
                new PersonPart(FindBlock(arm), new Vector2(0.2f, 1f), new Vector2(0.3f, 1.2f), 0.4f),
            ];
        }

        private static PixelRegion FindBlock(int number)
        {
            return new PixelRegion((number * BlockSide) + 1, 1, BlockSide - 2, BlockSide - 2);
        }
    }
}
