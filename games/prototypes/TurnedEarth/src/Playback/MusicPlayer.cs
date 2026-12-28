// 261227_code
// 261227_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.TurnedEarth.Animating;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Rules;
using Shvlchck.Music;

namespace Shvlchck.Games.TurnedEarth.Playback;

/// <summary>
/// Plays the song and changes it to fit the battle. It follows only what the villagers know, and never changes the game.
/// </summary>
/// <remarks>
/// After a battle the song plays its short tune over the planning music, then its outro, and then nothing. It begins again from its
/// intro with the title or with another battle.
/// </remarks>
internal sealed class MusicPlayer
{
    private const int Seed = 1;

    private readonly MusicFile file;
    private readonly SoundMixer mixer;
    private readonly SongPlayer player;

    /// <summary>Its own, because the numbers of the game must stay the same with and without music.</summary>
    private readonly RandomNumbers random = new(Seed);

    private BattleDesk? followed;

    /// <summary>The battle that is over, or null while none is.</summary>
    private BattleDesk? finished;

    private bool isEndAsked;

    /// <summary>Whether the battle that has just ended is won, or null when its short tune has been asked for.</summary>
    private bool? pendingResult;
    private bool isRaidersMusic;
    private bool hasGreetedBadger;
    private float secondsWatched;
    private float secondsOfRaiders;
    private int closedHoles;
    private string askedState;

    /// <summary>Reads the song. Nothing is heard before the first <see cref="Step"/>.</summary>
    /// <exception cref="ShvlchckException">Thrown when the song is missing or damaged, or lacks a state.</exception>
    public MusicPlayer(GameData data, MusicFile file, SoundMixer mixer)
    {
        this.file = file;
        this.mixer = mixer;
        Song song = Song.Load(data, file.Song);
        string[] mistakes = [.. file.FindMistakes(song.StateNames)];

        if (mistakes.Length > 0)
        {
            throw DataMistake.In(MusicFile.FileName, mistakes);
        }

        askedState = file.States.Menus;
        player = new SongPlayer(song, askedState);
    }

    /// <summary>Gets the state that the song was asked for in the last step, or null when it was not asked.</summary>
    public string? RequestedState { get; private set; }

    /// <summary>Gets the short tune that the song was asked for in the last step, or null.</summary>
    public SongStinger? RequestedStinger { get; private set; }

    /// <summary>Gets whether the song was asked for its outro.</summary>
    public bool IsEndAsked => isEndAsked;

    /// <summary>Goes on by one step.</summary>
    /// <param name="screen">What the player sees.</param>
    /// <param name="desk">The battle after the step.</param>
    /// <param name="isPlayed">Whether the battle was played in this step.</param>
    /// <param name="seconds">The length of the step.</param>
    public void Step(GameScreen screen, BattleDesk desk, bool isPlayed, float seconds)
    {
        RequestedState = null;
        RequestedStinger = null;
        mixer.PlayMusic(player, file.Volume, followed is null && finished is null ? file.FadeSeconds : 0f);

        if (finished is not null && pendingResult is bool isWon)
        {
            pendingResult = null;
            AskFor(file.States.Planning);
            PlayStinger(isWon ? file.Stingers.Won : file.Stingers.Lost);
        }

        if (finished is not null)
        {
            if (desk == finished && screen != GameScreen.Title)
            {
                EndWhenTheStingerIsOver();
                return;
            }

            BeginAgain();
        }

        if (desk != followed)
        {
            Follow(desk);
        }

        if (screen == GameScreen.Playing)
        {
            if (isPlayed)
            {
                FollowBattle(desk, seconds);
                AskFor(FindState(desk));
            }
        }
        else
        {
            AskFor(file.States.Menus);
        }
    }

    /// <summary>Has the next <see cref="Step"/> play the short tune for the end of a battle, over the planning music, which then ends.</summary>
    public void EndBattle(BattleDesk desk, bool isWon)
    {
        finished = desk;
        isEndAsked = false;
        isRaidersMusic = false;
        pendingResult = isWon;
    }

    public void ReportState(GameState state)
    {
        state.Add("state", player.State);
        state.Add("nextState", player.NextState);
        state.Add("stinger", player.Stinger?.ToString());
        state.Add("nextStinger", player.NextStinger?.ToString());
    }

    private void FollowBattle(BattleDesk desk, float seconds)
    {
        secondsWatched = desk.IsWatching ? secondsWatched + seconds : 0f;

        if (isRaidersMusic)
        {
            secondsOfRaiders += seconds;
            isRaidersMusic = desk.IsWatching || secondsOfRaiders < file.LeastSecondsOfRaiders;
        }
        else if (secondsWatched >= file.SecondsBeforeRaiders && desk.IsWatching)
        {
            isRaidersMusic = true;
            secondsOfRaiders = 0f;
        }

        if (!hasGreetedBadger && HasBadger(desk.Commander.Battle))
        {
            hasGreetedBadger = true;
            PlayStinger(file.Stingers.BadgerAppears);
        }

        for (int index = 0; index < desk.Acts.Happened.Count; index++)
        {
            if (desk.Acts.Happened[index].Kind == ActMomentKind.GotStuck)
            {
                PlayStinger(file.Stingers.BadgerStuck);
            }
        }

        if (desk.Commander.View.ClosedHoles > closedHoles)
        {
            PlayStinger(file.Stingers.HoleClosed);
        }

        closedHoles = desk.Commander.View.ClosedHoles;
    }

    private string FindState(BattleDesk desk)
    {
        if (HasBadger(desk.Commander.Battle))
        {
            return isRaidersMusic ? file.States.Badger : file.States.BadgerPlanning;
        }

        return isRaidersMusic ? file.States.Raiders : file.States.Planning;
    }

    /// <summary>Whether the badger is still in the battle. Both sides always know that.</summary>
    private static bool HasBadger(Battle battle)
    {
        int badger = battle.Setup.Badger;
        return badger != Battle.Nobody && !battle.GetPiece(badger).IsOut;
    }

    /// <summary>A battle that has just begun, or was continued, makes no noise about what is there already.</summary>
    private void Follow(BattleDesk desk)
    {
        followed = desk;
        isRaidersMusic = false;
        hasGreetedBadger = false;
        secondsWatched = 0f;
        closedHoles = desk.Commander.View.ClosedHoles;
    }

    private void EndWhenTheStingerIsOver()
    {
        if (!isEndAsked && player.Stinger is null && player.NextStinger is null)
        {
            isEndAsked = true;
            player.End();
        }
    }

    private void BeginAgain()
    {
        finished = null;
        isEndAsked = false;
        followed = null;
        player.GoTo(SongSection.Intro);
    }

    private void AskFor(string state)
    {
        if (state != askedState)
        {
            askedState = state;
            RequestedState = state;
            player.SetState(state);
        }
    }

    private void PlayStinger(SongStinger? stinger)
    {
        if (stinger is SongStinger chosen)
        {
            RequestedStinger = chosen;
            player.PlayStinger(chosen, random);
        }
    }
}
