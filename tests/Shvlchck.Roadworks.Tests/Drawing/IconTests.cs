// 261227_code
// 261228_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Roadworks.Tests.Drawing;

/// <summary>
/// Draws the icon from the shapes of the game. After a change to the buggy, look at the new picture that the failing test names, and
/// copy it to <c>games/prototypes/Roadworks/src/data/art/icon.png</c>.
/// </summary>
[Collection(SavedPicture.CollectionName)]
public sealed class IconTests
{
    /// <summary>The export command needs exactly this size.</summary>
    private const int Size = 1024;

    // The rounded square has the same size as on the icons of the other games.
    private const float Margin = 64f;
    private const float RoundingRadius = 180f;

    [Fact]
    public void TheIconShowsTheBuggyAsItIsInTheGame()
    {
        Image icon = SavedPicture.Draw(() =>
        {
            using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
            using HeadlessGame<IconScene> scene = HeadlessGame.Start(
                start => new IconScene(start), canTakeScreenshots: true, screenSize: new ScreenSize(Size, Size), data: data);
            return CutToRoundedSquare(scene.TakeScreenshot());
        });

        SavedPicture.AssertLooksLike("Icon.png", icon);
    }

    private static Image CutToRoundedSquare(Image picture)
    {
        Image cut = new(picture.Width, picture.Height);

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                float inside = Math.Clamp(0.5f - GetDistanceFromSquare(x + 0.5f, y + 0.5f), 0f, 1f);
                cut.SetPixel(x, y, picture.GetPixel(x, y) with { Alpha = inside });
            }
        }

        return cut;
    }

    /// <summary>How far a place is outside of the rounded square. It is below 0 inside.</summary>
    private static float GetDistanceFromSquare(float x, float y)
    {
        const float HalfOfCore = (Size / 2f) - Margin - RoundingRadius;
        Vector2 fromCore = Vector2.Abs(new Vector2(x, y) - new Vector2(Size / 2f)) - new Vector2(HalfOfCore);
        float outsideCore = Vector2.Max(fromCore, Vector2.Zero).Length();
        return outsideCore + MathF.Min(MathF.Max(fromCore.X, fromCore.Y), 0f) - RoundingRadius;
    }
}
