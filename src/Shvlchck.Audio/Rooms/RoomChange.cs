// 270101_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>The echo of the listener's room, and that of the room before, which fades out while the new one comes in.</summary>
internal sealed class RoomChange
{
    /// <summary>How long one room takes to fade into the next one.</summary>
    private const float ChangeSeconds = 0.4f;

    /// <summary>When a third room comes, the oldest one has to hurry.</summary>
    private const float HurriedSeconds = 0.05f;

    /// <summary>Below this nobody hears anything, so an echo is over.</summary>
    private const float Silence = 0.00001f;

    private readonly float[] input = new float[SoundMixer.LongestPart / SoundMixer.ChannelCount];
    private Slot current = new();
    private Slot before = new();

    /// <summary>Gets whether an echo is heard, so that sounds have to go into it.</summary>
    public bool IsHeard => current.Settings is not null || before.Settings is not null;

    /// <summary>Gets what goes into the room, one sample for both sides together. Sounds add to it.</summary>
    public Span<float> Input => input;

    /// <summary>Goes to another room, or to other walls.</summary>
    /// <param name="wanted">What the room of the listener sounds like, or null for outside.</param>
    public void GoTo(SoundRoomSettings? wanted)
    {
        if (current.Is(wanted))
        {
            return;
        }

        if (before.Is(wanted) || before.Settings is null)
        {
            (current, before) = (before, current);

            if (!current.Is(wanted))
            {
                current.Begin(wanted);
            }
        }

        // Otherwise the oldest room is still heard. It hurries, and the next part looks again.
        before.MustHurry = !current.Is(wanted);
    }

    /// <summary>Adds the echo of what is in <see cref="Input"/>, and empties that.</summary>
    /// <param name="output">Left and right samples in turns.</param>
    public void AddTo(Span<float> output)
    {
        Span<float> heard = input.AsSpan(0, output.Length / SoundMixer.ChannelCount);
        current.AddTo(output, heard, wantedShare: 1f, ChangeSeconds);
        before.AddTo(output, default, wantedShare: 0f, before.MustHurry ? HurriedSeconds : ChangeSeconds);
        heard.Clear();
    }

    /// <summary>One room, and how much of it is heard.</summary>
    private sealed class Slot
    {
        private readonly RoomEcho echo = new();
        private float share;
        private int silentSamples;

        public SoundRoomSettings? Settings { get; private set; }

        public bool MustHurry { get; set; }

        public bool Is(SoundRoomSettings? wanted)
        {
            return ReferenceEquals(Settings, wanted) || (Settings is not null && Settings == wanted);
        }

        public void Begin(SoundRoomSettings? settings)
        {
            Settings = settings;
            MustHurry = false;
            share = 0f;
            silentSamples = 0;

            if (settings is not null)
            {
                echo.Begin(settings);
            }
        }

        /// <param name="output">Gets the echo.</param>
        /// <param name="heard">What goes into the room, or nothing when the listener has left it.</param>
        /// <param name="wantedShare">How much of it is heard in the end.</param>
        /// <param name="seconds">How long that takes.</param>
        public void AddTo(Span<float> output, ReadOnlySpan<float> heard, float wantedShare, float seconds)
        {
            if (Settings is null || (!heard.ContainsAnyExcept(0f) && silentSamples > echo.LongestWay && share == wantedShare))
            {
                return;
            }

            float change = 1f / (seconds * SoundMixer.SamplesPerSecond);

            for (int index = 0; index < output.Length; index += SoundMixer.ChannelCount)
            {
                share += Math.Clamp(wantedShare - share, -change, change);
                float sample = heard.IsEmpty ? 0f : heard[index / SoundMixer.ChannelCount];
                (float left, float right) = echo.Step(sample);
                output[index] += left * share;
                output[index + 1] += right * share;
                silentSamples = MathF.Abs(sample) + MathF.Abs(left) + MathF.Abs(right) < Silence ? silentSamples + 1 : 0;
            }

            if (wantedShare == 0f && share == 0f)
            {
                Settings = null;
            }
        }
    }
}
