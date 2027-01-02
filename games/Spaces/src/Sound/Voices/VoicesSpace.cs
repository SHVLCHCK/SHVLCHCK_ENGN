// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;
using Shvlchck.Voices;

namespace Shvlchck.Games.Spaces.Hearing.Voices;

/// <summary>Blocks speak with voices that the engine makes. Their mouths move, and each word appears when it is said.</summary>
internal sealed class VoicesSpace : ISpace, IDisposable
{
    /// <summary>How far the frame is from the block that speaks.</summary>
    private const float FrameTiles = 0.25f;

    private readonly SpaceTools tools;
    private readonly VoicesSpaceFile file;
    private readonly SpeechPlayer speech;
    private readonly (string Name, Feeling? Feeling)[] feelings;
    private readonly int[] nextLines;
    private readonly Camera camera;
    private string line = "";
    private float mouth;

    public VoicesSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(VoicesSpaceFile.FileName, VoicesSpaceFile.Format);

        if (file.Speakers.Count == 0 || file.Speakers.Any(speaker => speaker.Lines.Count == 0))
        {
            throw DataMistake.In(VoicesSpaceFile.FileName, "Somebody has to speak, and everybody needs a line.");
        }

        speech = new SpeechPlayer(
            tools.Mixer, VoiceBank.Load(tools.Data, VoicesSpaceFile.VoicesFileName, VoicesSpaceFile.WordsFileName));
        FeelingsFile known = tools.Data.Read(VoicesSpaceFile.FeelingsFileName, FeelingsFile.Format);
        feelings = [(file.NoFeelingText, null), .. known.Feelings.Select(feeling => (feeling.Key, (Feeling?)feeling.Value))];
        nextLines = new int[file.Speakers.Count];
        camera = Camera.CreateForMap(FindPlace(file.Speakers.Count - 1).X + file.TilesBetween, file.Tiles, tilesAround: 3f);
    }

    /// <summary>The number of the one who speaks when the player asks.</summary>
    public int Chosen { get; private set; }

    public string FeelingName => feelings[ChosenFeeling].Name;

    public VoiceMode Mode => speech.Mode;

    /// <summary>The part of the line that was already said.</summary>
    public string Words { get; private set; } = "";

    public bool IsSpeaking { get; private set; }

    public string TopText => file.TopText.Fill(
        ("name", file.Speakers[Chosen].Name), ("feeling", FeelingName), ("mode", DescribeMode()), ("words", Words));

    public string HelpText => file.HelpText;

    private int ChosenFeeling { get; set; }

    public void Step(InputState input)
    {
        int speaker = Math.Clamp(Chosen + ReadPresses(input, "move-right", "move-left"), 0, file.Speakers.Count - 1);

        if (speaker != Chosen)
        {
            speech.Stop();
            (Chosen, line) = (speaker, "");
        }

        int feeling = ChosenFeeling + ReadPresses(input, "move-up", "move-down");
        ChosenFeeling = (feeling + feelings.Length) % feelings.Length;

        if (input.WasPressed("change"))
        {
            // The mode counts from the next line on.
            speech.Mode = (VoiceMode)(((int)speech.Mode + 1) % Enum.GetValues<VoiceMode>().Length);
        }

        if (input.WasPressed("use"))
        {
            SayNextLine();
        }

        // The voice follows the loudspeakers, so this is only for the eyes. No rule of a game may wait for it.
        IsSpeaking = speech.IsSpeaking;
        Words = line.Length == 0 ? "" : line[..speech.CharactersBegun];
        mouth = speech.MouthOpenness;
    }

    public void Rest()
    {
        speech.Stop();
    }

    public void Draw(Frame frame, float blend)
    {
        BlockPainter blocks = tools.Blocks;
        frame.Clear(blocks.Look.Outside);
        frame.UseCamera(camera);
        Vector2 size = new(file.Tiles);

        for (int index = 0; index < file.Speakers.Count; index++)
        {
            Vector2 feet = FindPlace(index);
            blocks.DrawBlock(frame, feet, size, file.Speakers[index].Color, Vector2.Zero);
            DrawFace(frame, feet, index == Chosen && IsSpeaking ? mouth : 0f);

            if (index == Chosen)
            {
                blocks.DrawFrame(frame, feet - new Vector2((size.X / 2f) + FrameTiles, FrameTiles), size + new Vector2(2f * FrameTiles), blocks.Look.Mark);
            }
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("chosen", Chosen);
        state.Add("feeling", FeelingName);
        state.Add("mode", Mode);
        state.Add("words", Words);
    }

    public void Dispose()
    {
        speech.Stop();
    }

    private static int ReadPresses(InputState input, string forward, string back)
    {
        return (input.WasPressed(forward) ? 1 : 0) - (input.WasPressed(back) ? 1 : 0);
    }

    private void SayNextLine()
    {
        Speaker speaker = file.Speakers[Chosen];
        line = speaker.Lines[nextLines[Chosen]];
        nextLines[Chosen] = (nextLines[Chosen] + 1) % speaker.Lines.Count;
        speech.Say(speaker.Voice, line, feelings[ChosenFeeling].Feeling, musicDip: file.MusicDip);
    }

    private string DescribeMode()
    {
        return Mode switch
        {
            VoiceMode.OnlyMurmurs => file.MurmursText,
            VoiceMode.Silent => file.SilentText,
            _ => file.WordsText,
        };
    }

    private Vector2 FindPlace(int speaker)
    {
        return new Vector2((speaker + 1) * file.TilesBetween, 0f);
    }

    /// <summary>A closed mouth is a line, and an open one is a thick line.</summary>
    private void DrawFace(Frame frame, Vector2 feet, float openness)
    {
        BlockPainter blocks = tools.Blocks;
        float unit = file.Tiles / 10f;
        Vector2 left = new(-unit, 0f);
        Vector2 middle = feet + new Vector2(0f, 3f * unit);
        float thickness = 1f + (openness * 3f * unit / blocks.Look.LineTiles);
        blocks.DrawLine(frame, middle + (2f * left), middle - (2f * left), blocks.Look.Outside, thickness);

        foreach (float side in (ReadOnlySpan<float>)[-2f, 2f])
        {
            Vector2 eye = feet + new Vector2(side * unit, 7f * unit);
            blocks.DrawLine(frame, eye + (left / 2f), eye - (left / 2f), blocks.Look.Mark);
        }
    }
}
