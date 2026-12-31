// 261230_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spadework.Files;
using Shvlchck.Games.Spadework.Playback;
using Shvlchck.Games.Spadework.Rules;
using Shvlchck.Music;
using Shvlchck.Platforming.Tests;
using Shvlchck.Spadework.Tests.Rules;

namespace Shvlchck.Spadework.Tests.Playback;

/// <summary>What the music should fit to in a level.</summary>
public sealed class MusicFollowerTests : IDisposable
{
    private const int StepsBeforeCalm = 3 * TestFeel.StepsPerSecond;

    private readonly GameData data = GameData.OpenFolder(TestData.Folder);

    public void Dispose()
    {
        data.Dispose();
    }

    [Theory]
    [InlineData(4f, 0f, true)]
    [InlineData(3.9f, 10f, false)]
    [InlineData(10f, 2f, true)]
    [InlineData(10f, 1.9f, false)]
    public void ACreatureIsNearInsideBothDistances(float tilesToEachSide, float tilesUpAndDown, bool isNear)
    {
        // The upper beetle stands two tiles above her. The one on her own height, four tiles to the side, is only in the first two cases.
        bool isOnHerHeight = tilesUpAndDown is 0f or 10f;
        RoomPlayer player = isOnHerHeight
            ? new RoomPlayer(".S..#B#", "#######")
            : new RoomPlayer(".....", ".#B#.", ".###.", ".....", "..S..", "#####");
        NearDistance near = new() { TilesToEachSide = tilesToEachSide, TilesUpAndDown = isOnHerHeight ? tilesUpAndDown : tilesUpAndDown + 1f };

        Assert.Equal(isNear, MusicFollower.IsAnyCreatureNear(player.Room, near));
    }

    [Fact]
    public void ACreatureThatSheJumpedOnIsNotNear()
    {
        RoomPlayer player = new(".S.", "...", "...", "...", "#B#", "###");
        NearDistance near = new() { TilesToEachSide = 10f, TilesUpAndDown = 10f };
        Assert.True(MusicFollower.IsAnyCreatureNear(player.Room, near));

        player.HoldUntil(() => player.Count(RoomEventKind.CreatureStomped) == 1);

        Assert.False(MusicFollower.IsAnyCreatureNear(player.Room, near));
    }

    [Fact]
    public void ItGetsCalmOnlyAWhileAfterTheLastCreatureWasNear()
    {
        RoomPlayer player = new("#B#S....................", "########################");
        MusicFollower follower = CreateFollower(tilesToEachSide: 4f);
        Assert.Equal(MusicFollower.EnemyNear, FindMood(follower, player));

        player.HoldUntil(() => player.Feet.X > 8f, direction: 1f);

        for (int step = 0; step < StepsBeforeCalm; step++)
        {
            Assert.Equal(MusicFollower.EnemyNear, FindMood(follower, player));
        }

        Assert.Equal("calm", FindMood(follower, player));
    }

    [Fact]
    public void BeingNearlyBeatenCountsMoreThanACreatureAndEndsAtTheCheckpoint()
    {
        RoomPlayer player = new("...............", "#B#............", "###S...^^^^^^^^", "###############");
        MusicFollower follower = CreateFollower(tilesToEachSide: 100f, tilesUpAndDown: 100f);
        List<string> heard = [];

        player.HoldUntil(() => Look(player.Room.BeatenCount == 1), direction: 1f);

        Assert.Equal([MusicFollower.EnemyNear, MusicFollower.NearlyBeaten, MusicFollower.EnemyNear], heard);

        bool Look(bool isDone)
        {
            string mood = FindMood(follower, player);

            if (heard.Count == 0 || heard[^1] != mood)
            {
                heard.Add(mood);
            }

            return isDone;
        }
    }

    [Fact]
    public void SheIsNeverNearlyBeatenWhenTheFileSaysSo()
    {
        RoomPlayer player = new("...........", ".S...^^^^^^", "###########");
        MusicFollower follower = CreateFollower(nearlyBeatenHitsLeft: 0);

        player.HoldUntil(() => player.Room.Health.HitsLeft == 1, direction: 1f);

        Assert.Equal("calm", FindMood(follower, player));
    }

    [Fact]
    public void TheExitCountsMoreThanEverythingElse()
    {
        RoomPlayer player = new(".S..E#B#", "########");
        MusicFollower follower = CreateFollower(tilesToEachSide: 10f, nearlyBeatenHitsLeft: 100);
        Assert.Equal(MusicFollower.NearlyBeaten, FindMood(follower, player));

        player.HoldUntil(() => player.Room.IsFinished, direction: 1f);

        Assert.Equal(MusicFollower.LevelFinished, FindMood(follower, player));
        Assert.True(follower.Music.IsEnding);
        follower.Music.CalmDown();
        follower.Step(null, isBehindMenu: true);
        Assert.Equal("calm", follower.Music.Mood);
        Assert.False(follower.Music.IsEnding);
    }

    private static string FindMood(MusicFollower follower, RoomPlayer player)
    {
        follower.Step(player.Room, isBehindMenu: false);
        return follower.Music.Mood;
    }

    private MusicFollower CreateFollower(float tilesToEachSide = 5f, float tilesUpAndDown = 5f, int nearlyBeatenHitsLeft = 1)
    {
        MoodsFile file = new()
        {
            EnemyNear = new NearDistance { TilesToEachSide = tilesToEachSide, TilesUpAndDown = tilesUpAndDown },
            NearlyBeatenHitsLeft = nearlyBeatenHitsLeft,
        };
        return new MusicFollower(
            GameMusic.Load(data, MusicFollower.FileName, new SoundMixer(), TestFeel.StepsPerSecond, MusicFollower.Names), file);
    }
}
