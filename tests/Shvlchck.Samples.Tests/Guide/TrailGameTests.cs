// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about footprints, trampled grass and fog that parts.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class TrailGameTests : IDisposable
{
    private readonly GuideGameData folder = new(
        "trail-game",
        ("effects/nature-and-ground/footprints-in-snow.json", "effects/footprints-in-snow.json"));

    public void Dispose()
    {
        folder.Dispose();
    }

    [Fact]
    public void AWalkLeavesFootprintsAndOpensTheFog()
    {
        using HeadlessGame<TrailGame> game = HeadlessGame.Start(start => new TrailGame(start), data: folder.Data);
        game.Play("wait 30 steps");
        Assert.True(game.Game.Memory.IsEmpty);

        // Somebody who walks for two seconds takes four steps.
        game.Play("hold walk for 121 steps");
        Assert.Equal(4, game.PlayedSounds.Count(sound => sound.File == "effects/footprints-in-snow.json"));
        Assert.True(game.Game.Memory.Find(new Vector2(0.72f, 0.1f)).Depth > 0.04f);
        Assert.True(game.Game.Memory.Find(new Vector2(1.42f, -0.1f)).Depth > 0.04f);
        Assert.Equal(0f, game.Game.Memory.Find(new Vector2(1.05f, 0.5f)).Depth);
        Assert.True(game.Game.Memory.Find(game.Game.Player).Stirred > 0.9f);
    }

    [Fact]
    public void ThePictureShowsTheFootprints()
    {
        using HeadlessGame<TrailGame> walked = HeadlessGame.Start(start => new TrailGame(start), canTakeScreenshots: true, data: folder.Data);
        walked.Play("hold walk for 121 steps\nwait 480 steps");
        Image with = walked.TakeScreenshot();
        walked.Game.Memory.Clear();
        Image without = walked.TakeScreenshot();

        int changes = Enumerable.Range(0, with.Width * with.Height)
            .Count(place => with.GetPixel(place % with.Width, place / with.Width) != without.GetPixel(place % with.Width, place / with.Width));
        Assert.True(changes > 500);
    }
}
