// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Voices;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>A badger in its den says one line after another. The words appear with the voice, and a square opens like a mouth.</summary>
internal sealed class VoiceGame(GameStart start) : Game
{
    private static readonly string[] Lines = ["You call it your well. My mother dug it.", "I was not stealing. I was collecting."];

    private readonly SoundEcho den = new(new EchoSettings { Size = 9f, Strength = 0.45f, Seconds = 1.8f });
    private readonly MusicDip quietMusic = new() { Volume = 0.35f, SecondsDown = 0.25f, SecondsHeld = 0.8f, SecondsUp = 1.2f };
    private SoundMixer? mixer;
    private IReadOnlyDictionary<string, Feeling>? feelings;
    private SpeechPlayer? speech;
    private Sound? rumble;
    private PlayingSound playingRumble;
    private SpriteSheet? white;
    private Font? font;
    private int lineCount;
    private string text = "";

    protected override void Load(GameDevices devices)
    {
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(devices.Graphics.CreateTexture(pixel), pixelsPerUnit: 1f);
        font = Font.Load(start.Data, "fonts/plain.json", devices.Graphics);
        mixer = devices.Mixer;
        rumble = Sound.FromSamples("rumble", CreateRumble(), samplesPerSecond: 22050);

        VoiceBank voices = VoiceBank.Load(start.Data, "voices/voices.json", "voices/words.json");
        feelings = start.Data.Read("voices/feelings.json", FeelingsFile.Format).Feelings;
        speech = new SpeechPlayer(devices.Mixer, voices);
    }

    protected override void Update(StepTime time, InputState input)
    {
        if (input.WasPressed("press-button"))
        {
            if (speech!.IsSpeaking)
            {
                speech.Stop();
                playingRumble.Stop(fadeSeconds: 0.2f);
            }
            else
            {
                string line = Lines[lineCount % Lines.Length];
                speech.Say("badger", line, feelings!["proud"], echo: den, musicDip: quietMusic);
                playingRumble = mixer!.PlayEffect(rumble!, volume: 0.3f, echo: den);
                lineCount++;
            }
        }

        if (lineCount > 0)
        {
            text = Lines[(lineCount - 1) % Lines.Length][..speech!.CharactersBegun];
        }
    }

    protected override void Draw(Frame frame)
    {
        frame.Draw(new Sprite(white!) { Size = new Vector2(2f, 0.2f + speech!.MouthOpenness) });

        if (text.Length > 0)
        {
            frame.Draw(new Text(font!, text) { LineHeight = 0.8f, Position = new Vector3(-7f, -2f, 0f) });
        }
    }

    protected override void ReportState(GameState state)
    {
        state.Add("text", text);
        state.Add("isSpeaking", speech!.IsSpeaking);
        state.Add("isRumbling", playingRumble.IsPlaying);
    }

    /// <summary>Two seconds of a deep tone that gets quieter.</summary>
    private static float[] CreateRumble()
    {
        float[] samples = new float[2 * 22050];

        for (int index = 0; index < samples.Length; index++)
        {
            float share = index / (float)samples.Length;
            samples[index] = (1f - share) * MathF.Sin(MathF.Tau * 45f * index / 22050f);
        }

        return samples;
    }
}
