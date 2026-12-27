// 261226_code
// 261226_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Music;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Has a song for the village and one for the forest, and fades from one into the other when the player goes there.</summary>
internal sealed class TwoSongsGame(GameStart start) : Game
{
    private const float FadeSeconds = 2f;

    private SoundMixer? mixer;
    private SongPlayer? villageSong;
    private SongPlayer? forestSong;
    private bool isInForest;

    protected override void Load(GameDevices devices)
    {
        mixer = devices.Mixer;
        villageSong = new SongPlayer(Song.Load(start.Data, "songs/village.song"));
        forestSong = new SongPlayer(Song.Load(start.Data, "songs/forest.song"));
        mixer.PlayMusic(villageSong);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasPressed("use"))
        {
            isInForest = !isInForest;
        }

        mixer!.PlayMusic(isInForest ? forestSong! : villageSong!, fadeSeconds: FadeSeconds);
    }

    protected override void Draw(Frame frame)
    {
        frame.Clear(isInForest ? Color.Black : Color.White);
    }
}
