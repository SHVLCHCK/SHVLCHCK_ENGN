// 261231_code
// 261231_documentation
using Shvlchck.Traps;
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.Music;
using Shvlchck.Voices;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>
/// The music that follows the game, and the murmuring of whoever speaks. It only watches what happens and never changes it.
/// </summary>
internal sealed class GameAudio
{
    private const string MusicFileName = "music.json";

    private static readonly GameMusicNames Names = new()
    {
        Moods = ["landlord", "fight", "village", "tunnels"],
        Tunes = ["won", "beaten", "boss", "lost", "treasure", "upgrade", "level", "wall", "cleared"],
    };

    private readonly SpeechPlayer speech;
    private readonly IReadOnlyDictionary<string, string> voices;
    private RoomVisit? visit;
    private bool wasWon;
    private bool wasOver;
    private bool wasHallOver;
    private int broken;
    private int level = -1;
    private (string Who, string Words) said;

    public GameAudio(GameData data, SoundMixer mixer, int stepsPerSecond, IReadOnlyDictionary<string, string> voices)
    {
        Music = GameMusic.Load(data, MusicFileName, mixer, stepsPerSecond, Names);
        speech = new SpeechPlayer(mixer, VoiceBank.Load(data, "voices/voices.json")) { Mode = VoiceMode.OnlyMurmurs };
        this.voices = voices;
    }

    public GameMusic Music { get; }

    /// <summary>Plays one step.</summary>
    /// <param name="flow">What happens.</param>
    /// <param name="who">Who speaks now, or null when nobody does.</param>
    /// <param name="words">What they say.</param>
    public void Step(GameFlow flow, string? who, string? words)
    {
        Murmur(who, words);
        PlayTunes(flow);

        bool isBelow = flow.Village is null && flow.Screen is GameScreen.Playing or GameScreen.Paused or GameScreen.Bag;
        RoomVisit room = flow.Visit;
        bool isLandlord = isBelow && room.Hall is { IsOver: false };
        Music.SetMood("landlord", isLandlord);
        Music.SetMood("fight", isBelow && !isLandlord && !room.IsWon && room.Waves is not null);
        Music.SetMood("village", flow.Village is not null || flow.Screen is GameScreen.NightOver or GameScreen.NightWon or GameScreen.NightBeaten);
        Music.SetMood("tunnels", isBelow);
        Music.Step(screen: flow.Screen switch
        {
            GameScreen.Playing or GameScreen.Village => MusicScreen.Playing,
            GameScreen.Paused or GameScreen.VillagePaused => MusicScreen.Pause,
            _ => MusicScreen.Menu,
        });
    }

    private void Murmur(string? who, string? words)
    {
        if (who is null || words is null)
        {
            if (said != default)
            {
                speech.Stop();
                said = default;
            }
        }
        else if (said != (who, words))
        {
            said = (who, words);

            if (voices.TryGetValue(who, out string? voice))
            {
                speech.Say(voice, words);
            }
        }
    }

    /// <summary>Asks for a short tune where something happens. Of several in one step, the music plays the most important one.</summary>
    private void PlayTunes(GameFlow flow)
    {
        NightRun run = flow.Run;
        RoomVisit now = run.Visit;

        if (visit != now)
        {
            // What is so when she comes in is not news.
            visit = now;
            wasWon = now.IsWon;
            broken = now.SoftWalls.BrokenCount;
            wasHallOver = now.Hall?.IsOver == true;

            if (flow.Screen == GameScreen.Playing)
            {
                if (now.Hall is not null)
                {
                    Music.Play("boss");
                }
                else if (level >= 0 && run.Place.Level > level)
                {
                    Music.Play("level");
                }
            }

            level = run.Place.Level;
        }

        if (run.IsOver && !wasOver && run.WasBeaten)
        {
            Music.Play("beaten");
        }
        else if (run.IsOver && !wasOver && flow.Screen == GameScreen.NightWon)
        {
            Music.Play("won");
        }

        wasOver = run.IsOver;

        if (now.Hall?.IsOver == true && !wasHallOver)
        {
            Music.Play("won");
        }
        else if (now.IsWon && !wasWon && now.Waves is not null)
        {
            Music.Play("cleared");
        }

        wasWon = now.IsWon;
        wasHallOver = now.Hall?.IsOver == true;

        if (flow.HasJustChosen)
        {
            Music.Play("upgrade");
        }

        if (now.HasJustFoundThing && run.Place.Kind == RoomKinds.Lost)
        {
            Music.Play("lost");
        }
        else if (now.HasJustFoundThing && run.Place.Kind == RoomKinds.Treasure)
        {
            Music.Play("treasure");
        }

        if (now.SoftWalls.BrokenCount > broken)
        {
            Music.Play("wall");
        }

        broken = now.SoftWalls.BrokenCount;
    }
}
