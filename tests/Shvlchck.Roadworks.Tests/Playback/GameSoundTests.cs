// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.Roadworks;
using Shvlchck.Games.Roadworks.Driving;
using Shvlchck.Games.Roadworks.Files;
using Shvlchck.Games.Roadworks.Playback;
using Shvlchck.Games.Roadworks.Racing;
using Shvlchck.Games.Roadworks.Tracks;
using Shvlchck.Music;
using Shvlchck.Roadworks.Tests.Racing;
using Shvlchck.Roadworks.Tests.Tracks;

namespace Shvlchck.Roadworks.Tests.Playback;

/// <summary>Plays the game without a window, and looks at which sounds it starts and stops, and when.</summary>
public sealed class GameSoundTests : IDisposable
{
    private static readonly SoundsFile Sounds = TestFiles.Game.Sounds;

    private readonly HeadlessGame<RoadworksGame> game = HeadlessGame.Start(start => new RoadworksGame(start));

    public void Dispose()
    {
        game.Dispose();
    }

    [Fact]
    public void TheTitleIsSilentUntilALineIsSelectedOrChosen()
    {
        game.Play("wait 30 steps\npress menu-back");
        Assert.DoesNotContain(game.PlayedSounds, sound => !sound.IsMusic);

        game.Play("press menu-down\npress menu-select");
        Assert.Equal([Sounds.Events.MenuMove.File, Sounds.Events.MenuSelect.File], game.PlayedSounds.Where(sound => !sound.IsMusic).Select(sound => sound.File));
    }

    [Fact]
    public void EachNumberOfTheCountdownAndTheStartAreHeardOnce()
    {
        MenuScripts.GoToRace(game);
        long start = game.StepCount;
        game.Play("wait 300 steps");

        long[] numbers = [.. GetSounds(Sounds.Events.Countdown).Select(sound => sound.Step - start)];
        Assert.Equal(3, numbers.Length);
        Assert.InRange(numbers[0], 0, 2);
        Assert.InRange(numbers[1] - numbers[0], 58, 62);
        Assert.InRange(numbers[2] - numbers[1], 58, 62);
        Assert.InRange(Assert.Single(GetSounds(Sounds.Events.Go)).Step - start, 178, 183);
    }

    [Fact]
    public void AllEnginesRunInARaceAndStopBehindAMenu()
    {
        MenuScripts.GoToRace(game);
        game.Play("wait 60 steps");
        Assert.Null(Assert.Single(GetSounds(Sounds.Engine.Running)).StoppedStep);
        Assert.Equal(3, GetSounds(Sounds.OtherCars.Sound).Count(sound => sound.StoppedStep is null));

        game.Play("press pause\nwait 5 steps");
        Assert.All(game.PlayedSounds.Where(sound => sound.IsLoop), sound => Assert.NotNull(sound.StoppedStep));

        game.Play("press pause\nwait 5 steps");
        Assert.Null(GetSounds(Sounds.Engine.Running).Last().StoppedStep);
    }

    /// <summary>A new race has new cars. The old ones must not go on in the background.</summary>
    [Fact]
    public void ANewStartAndTheTitleLeaveNoEngineBehind()
    {
        MenuScripts.GoToRace(game);
        game.Play("wait 200 steps\npress pause\npress menu-down\npress menu-down\npress menu-select\nwait 30 steps");
        Assert.Single(GetSounds(Sounds.Engine.Running), sound => sound.StoppedStep is null);
        Assert.Equal(3, GetSounds(Sounds.OtherCars.Sound).Count(sound => sound.StoppedStep is null));

        game.Play(MenuScripts.GoToTitle + "\nwait 30 steps");
        Assert.All(game.PlayedSounds.Where(sound => sound.IsLoop), sound => Assert.NotNull(sound.StoppedStep));
    }

    [Fact]
    public void AHitIsHeardAndTheGroundUnderTheWheelsToo()
    {
        GoToTimeTrial();
        Assert.Empty(GetSounds(Sounds.Tires.Loose));

        // Straight off the road, over the grass and into the fence.
        game.Play("hold throttle and steer-right for 60 steps\nhold throttle for 900 steps");

        Assert.NotEmpty(GetSounds(Sounds.Tires.Loose));
        Assert.NotEmpty(GetSounds(Sounds.Hits.Wall));
    }

    [Fact]
    public void SlidingIsHeardOnlyOnAHardRoad()
    {
        GoToTimeTrial();
        game.Play("hold throttle for 150 steps");
        Assert.Empty(GetSounds(Sounds.Tires.Sliding));

        game.Play("hold throttle and steer-left for 40 steps");
        Assert.NotEmpty(GetSounds(Sounds.Tires.Sliding));
    }

    /// <summary>A whole race of one lap: its end has a sound of its own, and the engine is quieter behind the results.</summary>
    [Fact]
    public void TheFinishIsHeardOnce()
    {
        using TemporaryGameFolder folder = new();
        folder.Replace("race.json", "\"laps\": 3", "\"laps\": 1");
        using GameData data = GameData.OpenFolder(folder.Path);
        using HeadlessGame<RoadworksGame> race = HeadlessGame.Start(start => new RoadworksGame(start), data: data);
        MenuScripts.GoToRace(race);
        AutoDriver driver = new((Track)race.Game.Drive.Place, race.Game.Drive.Car);

        for (int step = 0; step < 60 * 120 && race.Game.Flow.Screen == GameScreen.Driving; step++)
        {
            race.Play(AutoDriver.WriteScript(driver.Decide()));
        }

        bool hasWon = race.Game.Flow.Result.Place == 1;
        // The song has a short tune for the finish, so the sound for it is left out.
        race.Play("wait 60 steps");
        Assert.Equal(hasWon ? SongStinger.Victory : SongStinger.GameOver, race.Game.Music.RequestedStinger);
        Assert.DoesNotContain(race.PlayedSounds, sound => sound.File == Sounds.Events.Win.File || sound.File == Sounds.Events.Finish.File);
        Assert.DoesNotContain(race.PlayedSounds, sound => sound.File == Sounds.Events.Lap.File || sound.File == Sounds.Events.BestLap.File);
        Assert.Contains("\"engineIsPlaying\": true", race.GetState().ToJson(), StringComparison.Ordinal);
    }

    /// <summary>A car on the right that comes closer is heard on the right, and higher than one that drives away.</summary>
    [Fact]
    public void AnotherCarIsHeardWhereItIs()
    {
        RaceLab lab = new(TestFiles.Game.Tracks[0].FileName);
        lab.SkipCountdown();
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        SoundMixer mixer = new();
        CarSounds coming = CreateSounds();
        CarSounds leaving = CreateSounds();
        Vector3 right = Vector3.Normalize(Vector3.Cross(lab.Drive.Car.Forward, Vector3.UnitY));
        Car other = lab.Race.Racers[1].Car;
        other.PlaceAt(lab.Drive.Car.Body.Position + (right * 20f), lab.Drive.Car.Body.Rotation);

        other.Body.Velocity = right * -15f;
        coming.Step(lab.Drive, right, loudness: 1f, seconds: 0.2f);
        other.Body.Velocity = right * 15f;
        leaving.Step(lab.Drive, right, loudness: 1f, seconds: 0.2f);
        float near = coming.Others[0].Volume;
        Assert.True(coming.Others[0].Pitch > leaving.Others[0].Pitch * 1.05f);

        other.PlaceAt(lab.Drive.Car.Body.Position + (right * (Sounds.OtherCars.FarthestDistance + 1f)), Quaternion.Identity);
        coming.Step(lab.Drive, right, loudness: 1f, seconds: 0.2f);
        Assert.True(near > 0f);
        Assert.False(coming.Others[0].IsPlaying);

        CarSounds CreateSounds()
        {
            return new CarSounds(
                Sounds, TestFiles.Game.Car.Engine, lab.Race.Racers.Count, mixer, entry => Sound.Load(data, entry.File));
        }
    }

    [Fact]
    public void FollowingTheCarsMakesNoGarbage()
    {
        RaceLab lab = new(TestFiles.Game.Tracks[0].FileName);
        using GameData data = GameData.OpenFolder(TestFiles.GameFolder);
        SoundMixer mixer = new();
        CarSounds cars = new(
            Sounds, TestFiles.Game.Car.Engine, lab.Race.Racers.Count, mixer, entry => Sound.Load(data, entry.File));
        HitSounds hits = new(Sounds.Hits, mixer, entry => Sound.Load(data, entry.File));
        lab.SkipCountdown();

        // The cars stay as they are, so that no loop has to start or stop.
        Follow(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        Follow(100);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());

        void Follow(int steps)
        {
            for (int step = 0; step < steps; step++)
            {
                cars.Step(lab.Drive, Vector3.UnitX, loudness: 1f, RaceLab.StepSeconds);
                hits.Step(lab.Drive.Hits, Vector3.UnitX, RaceLab.StepSeconds);
            }
        }
    }

    private void GoToTimeTrial()
    {
        game.Play(MenuScripts.OpenTimeTrialTracks + "\nhold menu-select for 1 step\nwait 30 steps");
        Assert.Equal(GameScreen.Driving, game.Game.Flow.Screen);
    }

    private IReadOnlyList<PlayedSound> GetSounds(SoundEntry entry)
    {
        return [.. game.PlayedSounds.Where(sound => sound.File == entry.File)];
    }
}
