// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.SoundMaking;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>
/// A moving picture of a sound: the time goes to the right, low tones are at the bottom, and strong ones are bright. Below is how loud all
/// of it is.
/// </summary>
/// <remarks>
/// It makes the same samples a second time, only for the eyes, so it works without a sound device and also for the cards of the library.
/// </remarks>
internal sealed class TonesScene
{
    public const int ColumnCount = 120;

    /// <summary>So much of a sound that goes on is seen at once. A sound that plays once fills the picture.</summary>
    public const float ShownSeconds = 6f;

    /// <summary>The most that is made in one step, so that dragging a slider never waits for a long thunder.</summary>
    public const float MostSecondsInOneStep = 0.7f;

    private const float ViewHeight = 8f;
    private const float Margin = 0.35f;
    private const float LoudnessHeight = 1.3f;
    private const float Gap = 0.25f;

    /// <summary>The softest sound that has a bar, in decibels.</summary>
    private const float SoftestDecibels = -54f;

    private static readonly (float Tone, string Name)[] Lines = [(100f, "100 Hz"), (1000f, "1000 Hz"), (10_000f, "10000 Hz")];

    private readonly ToneMeter meter = new();
    private readonly float[] pairs = new float[1024];
    private readonly float[] latest = new float[ToneMeter.PieceLength];
    private readonly float[] inOrder = new float[ToneMeter.PieceLength];
    private readonly float[,] tones = new float[ColumnCount, ToneMeter.BandCount];
    private readonly float[] loudness = new float[ColumnCount];
    private readonly float[] newBands = new float[ToneMeter.BandCount];
    private readonly Camera camera = new() { ViewHeight = ViewHeight };
    private SoundSettings? settings;
    private SoundGenerator? generator;
    private int chance = 1;
    private int nextLatest;
    private int samplesPerColumn = 1;
    private int samplesInColumn;
    private double sumInColumn;
    private int columnsMade;
    private double wantedSeconds;
    private long samplesMade;

    /// <summary>Whether it goes on until somebody stops it.</summary>
    public bool GoesOn => settings is not null && SoundRules.GoesOn(settings.Kind);

    /// <summary>How many seconds a sound has that plays once.</summary>
    public float Length => generator?.Length ?? 0f;

    /// <summary>Whether a sound that plays once is over.</summary>
    public bool IsOver => !GoesOn && wantedSeconds >= Length;

    /// <summary>How many columns of the picture were made so far.</summary>
    public int ColumnsMade => columnsMade;

    /// <summary>Gives how different the sound is with a number for chance. Two numbers in a row are always far from each other.</summary>
    public static float FindVariation(int chance)
    {
        const double GoldenPart = 0.6180339887;
        return (float)((((chance * GoldenPart) % 1.0) * 2.0) - 1.0);
    }

    /// <summary>Takes a sound. One that goes on changes without a break in its picture, and one that plays once begins again.</summary>
    /// <param name="shown">The effect with its controls used.</param>
    /// <param name="newChance">The number for chance.</param>
    public void SetUp(EffectFile shown, int newChance)
    {
        SoundSettings changed = SoundSettings.Create(shown);
        bool isOtherKind = settings?.Kind != changed.Kind;
        settings = changed;
        chance = newChance;

        if (isOtherKind)
        {
            generator = Generators.Create(changed.Kind);
        }

        if (isOtherKind || !GoesOn)
        {
            Restart(newChance);
        }
        else
        {
            generator!.Begin(changed.Kind.ToString(), changed, (uint)chance);
        }
    }

    /// <summary>Begins again with an empty picture.</summary>
    public void Restart(int newChance)
    {
        chance = newChance;
        generator!.Begin(settings!.Kind.ToString(), settings, (uint)chance, GoesOn ? 0f : FindVariation(chance));
        float seconds = GoesOn ? ShownSeconds : Length;
        samplesPerColumn = Math.Max(1, (int)(seconds * SoundMixer.SamplesPerSecond / ColumnCount));
        Array.Clear(tones);
        Array.Clear(loudness);
        Array.Clear(latest);
        nextLatest = 0;
        samplesInColumn = 0;
        sumInColumn = 0.0;
        columnsMade = 0;
        samplesMade = 0;
        wantedSeconds = 0.0;
    }

    /// <summary>Lets time go by. <see cref="MakePicture"/> then makes what is new.</summary>
    public void Step(float seconds)
    {
        wantedSeconds += seconds;
    }

    /// <summary>Goes to a moment at which the whole picture is full.</summary>
    public void GoToStill()
    {
        wantedSeconds = GoesOn ? ShownSeconds : Length;
        MakePicture(float.PositiveInfinity);
    }

    /// <summary>Makes the columns up to the present moment.</summary>
    /// <param name="mostSeconds">The most that is made now. The rest comes the next time.</param>
    public void MakePicture(float mostSeconds)
    {
        double until = Math.Min(wantedSeconds * SoundMixer.SamplesPerSecond, samplesMade + ((double)mostSeconds * SoundMixer.SamplesPerSecond));

        while (samplesMade < until)
        {
            int wantedPairs = (int)Math.Min(pairs.Length / SoundMixer.ChannelCount, Math.Ceiling(until - samplesMade));
            Span<float> piece = pairs.AsSpan(0, wantedPairs * SoundMixer.ChannelCount);
            int count = generator!.Read(piece);
            piece[count..].Clear();

            for (int index = 0; index < piece.Length; index += SoundMixer.ChannelCount)
            {
                Take((piece[index] + piece[index + 1]) / 2f);
            }

            samplesMade += wantedPairs;
        }
    }

    /// <summary>Draws the picture.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="backdrops">What draws boxes and has the colors.</param>
    /// <param name="hasWords">Whether the lines have words. They are too small to read on a card.</param>
    public void Draw(Frame frame, Backdrops backdrops, bool hasWords)
    {
        TonesEntry colors = backdrops.File.Tones;
        frame.Clear(colors.Background);
        frame.UseCamera(camera);
        float width = (ViewHeight * frame.ScreenSize.Width / frame.ScreenSize.Height) - (2f * Margin);
        Vector2 cell = new(width / ColumnCount, (ViewHeight - (2f * Margin) - LoudnessHeight - Gap) / ToneMeter.BandCount);
        Vector2 corner = new(-width / 2f, (-ViewHeight / 2f) + Margin);
        float bottom = corner.Y + LoudnessHeight + Gap;
        DrawLines(frame, backdrops, colors.Lines, bottom, cell.Y * ToneMeter.BandCount, width);
        int shown = Math.Min(columnsMade, ColumnCount);

        for (int index = 0; index < shown; index++)
        {
            int column = (columnsMade - shown + index) % ColumnCount;
            float x = corner.X + ((index + 0.5f) * cell.X);
            DrawColumn(frame, backdrops, colors, column, new Vector2(x, bottom), cell);
            float height = MathF.Max(0.03f, loudness[column] * LoudnessHeight);
            backdrops.DrawBox(frame, new Vector2(x, corner.Y + (height / 2f)), new Vector2(cell.X * 0.7f, height), colors.Loudness, layer: 1);
        }

        if (hasWords)
        {
            DrawWords(frame, backdrops.Training.Words, colors.Words, bottom, cell.Y * ToneMeter.BandCount);
        }
    }

    /// <summary>Gives how strong a tone was in one of the columns, from the oldest that is seen.</summary>
    internal float GetTone(int index, int band)
    {
        int shown = Math.Min(columnsMade, ColumnCount);
        return tones[(columnsMade - shown + index) % ColumnCount, band];
    }

    private static void DrawLines(Frame frame, Backdrops backdrops, Color color, float bottom, float height, float width)
    {
        const float Thickness = 0.02f;

        foreach ((float tone, _) in Lines)
        {
            float y = bottom + (ToneMeter.FindShare(tone) * height);
            backdrops.DrawBox(frame, new Vector2(0f, y), new Vector2(width, Thickness), color, layer: 0);
        }
    }

    private static void DrawWords(Frame frame, Font font, Color color, float bottom, float height)
    {
        const float LineHeight = 0.034f;
        float pixelsPerUnit = frame.ScreenSize.Height / ViewHeight;
        float size = frame.ScreenSize.Height * LineHeight;

        foreach ((float tone, string name) in Lines)
        {
            float y = (ViewHeight / 2f) - bottom - (ToneMeter.FindShare(tone) * height);
            SampleTexts.Write(frame, font, name, new Vector2((Margin + 0.08f) * pixelsPerUnit, (y * pixelsPerUnit) - size), size, color, TextAlignment.Left);
        }
    }

    private void DrawColumn(Frame frame, Backdrops backdrops, TonesEntry colors, int column, Vector2 foot, Vector2 cell)
    {
        const float Nothing = 0.04f;

        for (int band = 0; band < ToneMeter.BandCount; band++)
        {
            float strength = tones[column, band];

            if (strength > Nothing)
            {
                Vector2 middle = foot + new Vector2(0f, (band + 0.5f) * cell.Y);
                backdrops.DrawBox(frame, middle, cell * 0.92f, FindColor(colors, strength), layer: 1);
            }
        }
    }

    private static Color FindColor(TonesEntry colors, float strength)
    {
        const float Quarter = 0.35f;
        const float MostlyClear = 0.7f;
        return strength < Quarter ? Color.Blend(colors.Background, colors.Soft, strength / Quarter)
            : strength < MostlyClear ? Color.Blend(colors.Soft, colors.Clear, (strength - Quarter) / (MostlyClear - Quarter))
            : Color.Blend(colors.Clear, colors.Strong, (strength - MostlyClear) / (1f - MostlyClear));
    }

    private void Take(float sample)
    {
        latest[nextLatest] = sample;
        nextLatest = (nextLatest + 1) % latest.Length;
        sumInColumn += sample * sample;
        samplesInColumn++;

        if (samplesInColumn == samplesPerColumn)
        {
            FinishColumn();
        }
    }

    private void FinishColumn()
    {
        int column = columnsMade % ColumnCount;
        latest.AsSpan(nextLatest).CopyTo(inOrder);
        latest.AsSpan(0, nextLatest).CopyTo(inOrder.AsSpan(latest.Length - nextLatest));
        meter.Measure(inOrder, newBands);

        for (int band = 0; band < newBands.Length; band++)
        {
            tones[column, band] = newBands[band];
        }

        float decibels = 10f * MathF.Log10((float)(sumInColumn / samplesInColumn) + 1e-9f);
        loudness[column] = Math.Clamp(1f - (decibels / SoftestDecibels), 0f, 1f);
        samplesInColumn = 0;
        sumInColumn = 0.0;
        columnsMade++;
    }
}
