// 270102_code
// 270102_documentation
using Shvlchck.Audio;
using Shvlchck.Core;

namespace Shvlchck.CardMatchViews;

/// <summary>
/// The sounds of matches with cards, from the same file as their effects. Load them once, and give them to the <see cref="MatchShow"/> of each match.
/// It plays every sound when its event is shown, and not when the rules decide. A game that gives it none is silent.
/// </summary>
/// <remarks>However much happens, no more than a few sounds are heard at once, and the same one not twice in the same moment. The file says how many.</remarks>
public sealed class MatchSounds
{
    /// <summary>So that a sound that has to go does not end with a click.</summary>
    private const float FadeSeconds = 0.04f;

    private readonly SoundMixer mixer;
    private readonly MatchSoundSettings? settings;
    private readonly Dictionary<(string Name, string? Group), Choice> choices = [];
    private readonly List<HeardSound> heard = [];

    /// <summary>These are not the random numbers of the rules, so that a sound never changes a match.</summary>
    private readonly RandomNumbers random = new(seed: 1);

    private double now;

    private MatchSounds(GameData data, MatchSoundSettings? settings, SoundMixer mixer)
    {
        this.mixer = mixer;
        this.settings = settings;
        Dictionary<string, Sound> loaded = [];

        foreach ((string name, MatchSoundEntry entry) in settings?.Named ?? new Dictionary<string, MatchSoundEntry>())
        {
            choices.Add((name, null), CreateChoice(entry, entry.Files));

            foreach ((string group, IReadOnlyList<string> files) in entry.Groups ?? new Dictionary<string, IReadOnlyList<string>>())
            {
                choices.Add((name, group), CreateChoice(entry, files));
            }
        }

        Choice CreateChoice(MatchSoundEntry entry, IReadOnlyList<string> files)
        {
            return new Choice(entry, [.. files.Select(Load)]);
        }

        Sound Load(string file)
        {
            if (!loaded.TryGetValue(file, out Sound? sound))
            {
                sound = Sound.Load(data, file);
                loaded.Add(file, sound);
            }

            return sound;
        }
    }

    /// <summary>Gets how many sounds of the match are heard at the moment, such as for measuring.</summary>
    public int PlayingCount => heard.Count;

    /// <summary>Loads the sounds.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="effects">The effects, whose file says which sound belongs to what. Without <c>sounds</c> in it, matches are silent.</param>
    /// <param name="mixer">What plays them.</param>
    /// <returns>The sounds.</returns>
    /// <exception cref="ShvlchckException">Thrown when the file of a sound is missing or is no sound.</exception>
    public static MatchSounds Load(GameData data, MatchEffects effects, SoundMixer mixer)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(effects);
        ArgumentNullException.ThrowIfNull(mixer);
        return new MatchSounds(data, effects.File.Sounds, mixer);
    }

    /// <summary>Plays a sound that belongs to no event, such as when a player chooses a card. The limits are the same.</summary>
    /// <param name="name">The name of the sound in the file.</param>
    /// <param name="group">The group of cards whose version is heard, or null for the usual one.</param>
    /// <param name="volume">How loud it is, as a share of its own volume.</param>
    /// <param name="pan">Where it is heard, from -1 for left to 1 for right.</param>
    /// <returns>False when it is not heard: because it was heard just now, because too much is heard already, or because the file has no sounds.</returns>
    /// <exception cref="ArgumentException">Thrown when the file has no such sound.</exception>
    public bool Play(string name, string? group = null, float volume = 1f, float pan = 0f)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (settings is null)
        {
            return false;
        }

        if (!choices.TryGetValue((name, group), out Choice? choice) && !choices.TryGetValue((name, null), out choice))
        {
            throw new ArgumentException($"The match has no sound '{name}'. It has these: {string.Join(", ", settings.Named.Keys)}.", nameof(name));
        }

        if (now - choice.LastTime < settings.SecondsToSame || !MakeRoom(choice.Importance))
        {
            return false;
        }

        Sound sound = choice.Next(random);
        float pitch = 1f + random.NextFloat(-choice.PitchRange, choice.PitchRange);
        PlayingSound playing = mixer.PlayEffect(sound, Math.Clamp(choice.Volume * volume, 0f, 1f), Math.Clamp(pan, -1f, 1f), pitch);
        heard.Add(new HeardSound(playing, choice.Importance, now + (sound.Seconds / pitch)));
        choice.LastTime = now;
        return true;
    }

    /// <summary>Lets the time pass in which sounds end.</summary>
    internal void Step(float seconds)
    {
        now += seconds;

        for (int index = heard.Count - 1; index >= 0; index--)
        {
            if (heard[index].End <= now)
            {
                heard.RemoveAt(index);
            }
        }
    }

    internal float FindPan(float unitsBesideMiddle)
    {
        return Math.Clamp(unitsBesideMiddle * (settings?.PanPerUnit ?? 0f), -1f, 1f);
    }

    /// <summary>When every place is taken, ends the oldest one of the least important sounds, but only for a more important one.</summary>
    /// <returns>False when there is no room.</returns>
    private bool MakeRoom(int importance)
    {
        if (heard.Count < settings!.Most)
        {
            return true;
        }

        int least = 0;

        for (int index = 1; index < heard.Count; index++)
        {
            least = heard[index].Importance < heard[least].Importance ? index : least;
        }

        if (heard[least].Importance >= importance)
        {
            return false;
        }

        heard[least].Playing.Stop(FadeSeconds);
        heard.RemoveAt(least);
        return true;
    }

    /// <summary>A sound that is heard, in the order in which they began.</summary>
    private readonly record struct HeardSound(PlayingSound Playing, int Importance, double End);

    /// <summary>The files of a sound for one group of cards.</summary>
    private sealed class Choice(MatchSoundEntry entry, Sound[] sounds)
    {
        private int last = -1;

        public float Volume { get; } = entry.Volume ?? 1f;

        public float PitchRange { get; } = entry.PitchRange ?? 0f;

        public int Importance { get; } = entry.Importance ?? 0;

        /// <summary>When it was heard last.</summary>
        public double LastTime { get; set; } = double.NegativeInfinity;

        /// <summary>Chooses any of the files, but not the last one again.</summary>
        public Sound Next(RandomNumbers random)
        {
            int step = sounds.Length == 1 ? 0 : last < 0 ? random.NextInteger(0, sounds.Length - 1) : random.NextInteger(1, sounds.Length - 1);
            last = (Math.Max(last, 0) + step) % sounds.Length;
            return sounds[last];
        }
    }
}
