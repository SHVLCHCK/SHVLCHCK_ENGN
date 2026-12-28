// 261227_code
// 261227_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Opponent;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Games.CallASpade.Showing;
using Shvlchck.Music;

namespace Shvlchck.Games.CallASpade.Playback;

/// <summary>Plays the song and changes it to fit the game. It follows only what the picture shows, and never changes the game.</summary>
/// <remarks>
/// After a game, the tune for the end plays over the calm music of that game. After the closing scene the song plays its outro, and begins
/// again from its intro at the menu or with the next game.
/// </remarks>
internal sealed class MusicPlayer
{
    private const int Seed = 1;

    private readonly MusicFile file;
    private readonly SoundMixer mixer;
    private readonly SongPlayer player;

    /// <summary>Its own, because the numbers of the game must stay the same with and without music.</summary>
    private readonly RandomNumbers random = new(Seed);

    private DuelDesk? followed;
    private bool isLastCards;
    private bool isGameOver;

    /// <summary>Whether the game that has just ended is won, or null when its tune has been asked for.</summary>
    private bool? pendingResult;
    private bool isEndWanted;
    private bool isEndAsked;
    private bool isStarted;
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

    /// <summary>Has the song play the tune for a knock at the door.</summary>
    public void Knock()
    {
        PlayStinger(file.Stingers.Knock);
    }

    /// <summary>Has the tune for the end of a game played, once the last card has landed.</summary>
    public void EndGame(bool isWon)
    {
        isGameOver = true;
        pendingResult = isWon;
    }

    /// <summary>Has the song play its outro once the tune is over.</summary>
    public void EndSong()
    {
        isEndWanted = true;
    }

    /// <summary>Goes on by one step.</summary>
    /// <param name="isAtTable">True while a game is on the table, also when it has just ended. Otherwise a menu or a talk is seen.</param>
    /// <param name="desk">The duel after the step.</param>
    /// <param name="movement">The picture of the table after the step.</param>
    public void Step(bool isAtTable, DuelDesk desk, TableMovement movement)
    {
        RequestedState = null;
        mixer.PlayMusic(player, file.Volume, isStarted ? 0f : file.FadeSeconds);
        isStarted = true;

        // A knock is asked for before this, so it must stay in what was asked.
        if (desk != followed)
        {
            Follow(desk);
        }

        if (isEndAsked && !isAtTable)
        {
            BeginAgain();
        }

        if (pendingResult is bool isWon && movement.IsTableSettled)
        {
            pendingResult = null;
            isLastCards = false;
            PlayStinger(isWon ? file.Stingers.Won : file.Stingers.Lost);
        }

        if (isAtTable && !isGameOver && !isLastCards && movement.CountDeck(desk) == 0)
        {
            isLastCards = true;

            if (player.NextStinger is null)
            {
                PlayStinger(file.Stingers.LastCard);
            }
        }

        AskFor(isAtTable ? FindState(desk) : file.States.Menus);

        if (isEndWanted && pendingResult is null && player.Stinger is null && player.NextStinger is null)
        {
            isEndWanted = false;
            isEndAsked = true;
            player.End();
        }
    }

    /// <summary>Forgets what was asked for in the step before.</summary>
    public void BeginStep()
    {
        RequestedStinger = null;
    }

    /// <summary>Plays the short tune for what a card did when it hit the ground. A second one takes the place of the first.</summary>
    public void React(in PlayOutcome outcome)
    {
        bool isPlayers = outcome.Side != ComputerPlayer.ItsSide;

        foreach (HoleChange change in outcome.Holes)
        {
            if (change.Kind == HoleChangeKind.Takes)
            {
                PlayStinger(isPlayers ? file.Stingers.Treasure : file.Stingers.OtherTreasure);
            }
            else if (change.Kind == HoleChangeKind.CavesIn)
            {
                PlayStinger(isPlayers ? file.Stingers.CaveIn : file.Stingers.Treasure);
            }
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("state", player.State);
        state.Add("nextState", player.NextState);
        state.Add("stinger", player.Stinger?.ToString());
        state.Add("nextStinger", player.NextStinger?.ToString());
    }

    private string FindState(DuelDesk desk)
    {
        if (desk.Opponent.Name == file.SlyGuest)
        {
            return isLastCards ? file.States.BadgerLastCards : file.States.Badger;
        }

        return isLastCards ? file.States.LastCards : file.States.Villagers;
    }

    private void Follow(DuelDesk desk)
    {
        followed = desk;
        isLastCards = false;
        isGameOver = desk.Duel.IsOver;
        pendingResult = null;
        isEndWanted = false;

        if (isEndAsked)
        {
            BeginAgain();
        }
    }

    private void BeginAgain()
    {
        isEndAsked = false;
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
