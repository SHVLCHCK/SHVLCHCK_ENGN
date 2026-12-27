// 261227_code
// 261227_documentation
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.TurnedEarth;
using Shvlchck.Games.TurnedEarth.Drawing;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Graphics;

namespace Shvlchck.TurnedEarth.Tests.Drawing;

/// <summary>Pictures of the real battles, without a window.</summary>
public sealed class BattlePictureTests
{
    /// <summary>Whoever is in the dark must not change a single pixel, or the picture would tell where they are.</summary>
    [Fact]
    public void NobodyInTheDarkChangesThePicture()
    {
        using TemporaryGameFolder folder = new();
        using Shot before = new(folder, TestFiles.NightMap, "wait 30 steps");

        // The rat at the right edge goes to another place that nobody sees.
        folder.Replace(TestFiles.NightMap, "\"T..........,,,..~~..r..T\"", "\"T..........,,,..~~...r.T\"");
        using Shot after = new(folder, TestFiles.NightMap, "wait 30 steps");

        Assert.Equal(0, CountOtherPixels(before.Picture, after.Picture));
    }

    /// <summary>The look of a battle changes with it, also when the game goes on to it by itself.</summary>
    [Fact]
    public void ANewBattleBringsItsOwnPlace()
    {
        using TemporaryGameFolder folder = new();
        using Shot begun = new(folder, TestFiles.BurrowMap, "wait 60 steps", isCalm: true);
        using Shot switchedTo = new(folder, "battles/orchard.json", "press fight-the-badger\nwait 60 steps", isCalm: true);

        // Everybody stands a little differently, because one of them has begun a step later. Flames would differ everywhere.
        Assert.InRange(CountOtherPixels(begun.Picture, switchedTo.Picture), 0, begun.Picture.Width * begun.Picture.Height / 100);
    }

    [Theory]
    [InlineData("\"usualPlace\": \"orchard\"", "\"usualPlace\": \"garden\"", "'garden'")]
    [InlineData("\"thing\": \"sails\"", "\"thing\": \"sail\"", "'sail'")]
    [InlineData("\"laid\": \"road\"", "\"laid\": \"street\"", "'street'")]
    [InlineData("\"pictures\": \"mill\"", "\"pictures\": \"mills\"", "'mills'")]
    [InlineData("\"usualGround\": \"floor\"", "\"usualGround\": \"stone\"", "'stone'")]
    public void AWrongNameInTheLookIsFoundAtTheStart(string right, string wrong, string expected)
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("look.json", right, wrong);

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => TestFiles.Read(folder.Path));

        Assert.Contains("look.json", mistake.Message);
        Assert.Contains(expected, mistake.Message);
    }

    [Fact]
    public void ADecorationOutsideOfItsMapIsAMistake()
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("look.json", "\"thing\": \"sails\", \"line\": 5", "\"thing\": \"sails\", \"line\": 50");

        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => TestFiles.Read(folder.Path, "battles/mill.json"));

        Assert.Contains("'sails' in line 50", mistake.Message);
    }

    /// <summary>The painters name these pictures in code, so no other check finds a missing one.</summary>
    [Fact]
    public void EveryPictureThatThePaintersNameIsThere()
    {
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        IReadOnlyDictionary<string, ThingPicture> things = data.Read(ThingPicturesFile.FileName, ThingPicturesFile.Format).Things;
        string[] named =
        [
            .. WayPictures.All, "unknown", "remembered", "hole-open", "hole-closed", "heap", "sacks-1", "sacks-2", "sacks-3",
            "mark-reach", "mark-danger", "mark-announced", "mark-dig", "mark-target", "mark-target-large", "mark-special", "mark-special-large",
            "mark-push", "mark-push-large", "frame-chosen", "frame-chosen-large", "frame-pointer", "frame-pointer-large",
            "ring-villager", "ring-raider", "ring-raider-corners-large", "shadow", "arrival", "heart", "heart-lost", "heart-threatened",
            "state-dazed", "state-held", "state-stuck", "state-slowed", "state-came-unseen",
        ];

        Assert.All(named, name => Assert.Contains(name, things.Keys));
    }

    internal static int CountOtherPixels(Image first, Image second)
    {
        return (from y in Enumerable.Range(0, first.Height)
                from x in Enumerable.Range(0, first.Width)
                where first.GetPixel(x, y) != second.GetPixel(x, y)
                select x).Count();
    }

    private sealed class Shot : IDisposable
    {
        private readonly HeadlessGame<TurnedEarthGame> game;

        public Shot(TemporaryGameFolder folder, string battle, string script, bool isCalm = false)
        {
            game = HeadlessGame.Start(start => new TurnedEarthGame(start, battle), canTakeScreenshots: true, data: folder.Data);
            game.Game.Light.IsCalm = isCalm;
            game.Play(script);
            Picture = game.TakeScreenshot();
        }

        public Image Picture { get; }

        public void Dispose()
        {
            game.Dispose();
        }
    }
}
