// 261229_code
// 261229_documentation
namespace Shvlchck.Audio;

/// <summary>Plays sounds, many at once. A game gets it when it loads.</summary>
/// <remarks>
/// There are three groups with a volume each: effects, voices and music. Most effects play once, and <see cref="PlayLoop"/> starts
/// one that goes on until it is stopped. An effect can also be made while it plays, such as rain. Music always goes on. It comes from a WAV file or is made while it plays. Voices are always made
/// while they play.<br/>
/// On a computer without a sound device everything works the same, but nothing is heard.<br/>
/// It can be used from several threads at once.
/// </remarks>
public sealed class SoundMixer
{
    /// <summary>The most effects that play at once. One more takes the place of the one that started first.</summary>
    public const int MostEffects = 64;

    /// <summary>
    /// The most loops from <see cref="PlayLoop"/> at once. They have their own places, so that other effects never end them.
    /// </summary>
    public const int MostLoops = 32;

    /// <summary>
    /// The most effects at once that are made while they play. They have their own places. One more that plays once takes the place of
    /// the one that started first, but never of one that goes on.
    /// </summary>
    public const int MostLiveEffects = 32;

    /// <summary>The most voices that speak at once. One more takes the place of the one that started first.</summary>
    public const int MostVoices = 8;

    /// <summary>The most echoes that are heard at once, each for any number of sounds.</summary>
    public const int MostEchoes = 8;

    /// <summary>The slowest and lowest that a sound can be played, compared to its normal pitch.</summary>
    public const float LowestPitch = 0.125f;

    /// <summary>The fastest and highest that a sound can be played, compared to its normal pitch.</summary>
    public const float HighestPitch = 8f;

    /// <summary>The longest time, in seconds, in which one piece of music can fade into another, or a sound can fade out.</summary>
    public const float LongestMusicFade = 60f;

    /// <summary>What the mixer makes. SDL turns it into what the speakers need.</summary>
    internal const int SamplesPerSecond = 48_000;

    /// <summary>Left and right.</summary>
    internal const int ChannelCount = 2;

    /// <summary>
    /// How many samples, left and right together, are mixed at once. The sound device usually asks for this many.
    /// </summary>
    internal const int LongestPart = 1024;

    /// <summary>
    /// One for the music that plays, one for older music that fades out slowly, and one for even older music, which then has to hurry.
    /// </summary>
    private const int MusicVoiceCount = 3;

    /// <summary>Quieter samples are not changed. Louder ones are bent, so that they get close to 1 but never above it.</summary>
    private const float LoudestUnchanged = 0.8f;

    /// <summary>
    /// The speakers ask for sound on a thread of their own. The slowest thing that happens while this is held is making a few
    /// milliseconds of live music, which takes a small part of a millisecond.
    /// </summary>
    private readonly Lock access = new();

    private readonly Voice[] effects = CreateVoices(MostEffects);

    private readonly Voice[] loops = CreateVoices(MostLoops);

    private readonly LiveEffectVoice[] liveEffects = [.. Enumerable.Range(0, MostLiveEffects).Select(_ => new LiveEffectVoice())];

    private readonly LiveSoundVoice[] speakingVoices = [.. Enumerable.Range(0, MostVoices).Select(_ => new LiveSoundVoice())];

    private readonly ActiveEchoes echoes = new();

    /// <summary>Null until the game asks for it, so that other games pay nothing.</summary>
    private SoundSpace? space;

    private readonly Voice[] music = CreateVoices(MusicVoiceCount);

    /// <summary>The same for music that is made while it plays. Only one of all music voices is not fading out.</summary>
    private readonly LiveVoice[] liveMusic = [.. Enumerable.Range(0, MusicVoiceCount).Select(_ => new LiveVoice())];

    private readonly float[] liveSamples = new float[LongestPart];

    /// <summary>One sound alone, before it goes to the others and to its echo.</summary>
    private readonly float[] echoingSamples = new float[LongestPart];

    /// <summary>The volume of a group for each pair of samples, because the music can get quieter in the middle of a part.</summary>
    private readonly float[] groupVolumes = new float[LongestPart / ChannelCount];

    /// <summary>The number of the sound that each place for effects or voices has or had. A sound that started later has a higher one.</summary>
    private readonly long[] effectNumbers = new long[MostEffects];
    private readonly long[] liveEffectNumbers = new long[MostLiveEffects];
    private readonly long[] voiceNumbers = new long[MostVoices];
    private readonly long[] loopNumbers = new long[MostLoops];

    /// <summary>The number of the last sound, which <see cref="SoundStopped"/> tells again.</summary>
    private long lastSoundNumber;

    private MusicDipper musicDipper = new();

    private long currentMusicNumber;
    private int currentMusic;
    private int currentLiveMusic;
    private float effectsVolume = 1f;
    private float voicesVolume = 1f;
    private float musicVolume = 1f;
    private bool isSilenced;
    private FinalVolume finalVolume = new();

    /// <summary>Gets or sets the volume of everything together, from 0 for silent to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the volume is not from 0 to 1.
    /// </exception>
    public float MainVolume
    {
        get
        {
            lock (access)
            {
                return field;
            }
        }

        set
        {
            ThrowIfOutside(value, 0f, 1f, nameof(MainVolume));

            lock (access)
            {
                field = value;
            }
        }
    } = 1f;

    /// <summary>
    /// Whether nothing is heard for now, such as while the window is in the background. Every sound goes on meanwhile.
    /// </summary>
    internal bool IsSilenced
    {
        get
        {
            lock (access)
            {
                return isSilenced;
            }
        }

        set
        {
            lock (access)
            {
                isSilenced = value;
            }
        }
    }

    /// <summary>Gets or sets the volume of all effects, from 0 for silent to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the volume is not from 0 to 1.
    /// </exception>
    public float EffectsVolume
    {
        get
        {
            lock (access)
            {
                return effectsVolume;
            }
        }

        set
        {
            ThrowIfOutside(value, 0f, 1f, nameof(EffectsVolume));

            lock (access)
            {
                effectsVolume = value;
            }
        }
    }

    /// <summary>Gets or sets the volume of all voices, from 0 for silent to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the volume is not from 0 to 1.
    /// </exception>
    public float VoicesVolume
    {
        get
        {
            lock (access)
            {
                return voicesVolume;
            }
        }

        set
        {
            ThrowIfOutside(value, 0f, 1f, nameof(VoicesVolume));

            lock (access)
            {
                voicesVolume = value;
            }
        }
    }

    /// <summary>Gets or sets the volume of the music, from 0 for silent to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the volume is not from 0 to 1.
    /// </exception>
    public float MusicVolume
    {
        get
        {
            lock (access)
            {
                return musicVolume;
            }
        }

        set
        {
            ThrowIfOutside(value, 0f, 1f, nameof(MusicVolume));

            lock (access)
            {
                musicVolume = value;
            }
        }
    }

    /// <summary>Gets where sounds with a place are heard, with a listener, rooms and doors.</summary>
    /// <remarks>It is made when a game asks for it the first time, which is best while the game loads.</remarks>
    public SoundSpace Space
    {
        get
        {
            lock (access)
            {
                return space ??= new SoundSpace(this, access);
            }
        }
    }

    /// <summary>Called for each effect and voice, and for music that was not playing yet. It is null while a person plays.</summary>
    internal Action<StartedSound>? SoundStarted { get; init; }

    /// <summary>Called with the number of a sound that is stopped before its end. It is null while a person plays.</summary>
    internal Action<long>? SoundStopped { get; init; }

    /// <summary>How many effects are being played. Tests use this.</summary>
    internal int PlayingEffects
    {
        get
        {
            lock (access)
            {
                return effects.Count(voice => voice.IsPlaying);
            }
        }
    }

    /// <summary>Plays an effect once.</summary>
    /// <param name="sound">The sound.</param>
    /// <param name="volume">How loud it is, from 0 for silent to 1 for as loud as in the file.</param>
    /// <param name="pan">Where it is, from -1 for only left to 1 for only right.</param>
    /// <param name="pitch">
    /// How fast it is played, which also makes it higher or lower. 2 is twice as fast and one octave higher. It can be from
    /// <see cref="LowestPitch"/> to <see cref="HighestPitch"/>.
    /// </param>
    /// <param name="echo">The echo of the place where it is, or null for none.</param>
    /// <returns>The playing sound. Only a game that wants to stop it early needs it.</returns>
    /// <exception cref="ArgumentNullException">Thrown when there is no sound.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is outside its limits.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="MostEchoes"/> other echoes are heard.
    /// </exception>
    public PlayingSound PlayEffect(Sound sound, float volume = 1f, float pan = 0f, float pitch = 1f, SoundEcho? echo = null)
    {
        ArgumentNullException.ThrowIfNull(sound);
        ThrowIfOutside(volume, 0f, 1f, nameof(volume));
        ThrowIfOutside(pan, -1f, 1f, nameof(pan));
        ThrowIfOutside(pitch, LowestPitch, HighestPitch, nameof(pitch));

        int place;
        long number;

        lock (access)
        {
            AddEcho(echo);
            place = FindPlace(effects, effectNumbers);
            number = NumberNextSound(effectNumbers, place);
            effects[place].Start(sound, volume, pan, pitch, loops: false, effectsVolume, echo);
        }

        SoundStarted?.Invoke(new StartedSound(sound.Name, IsMusic: false, volume, pan, pitch) { Number = number });
        return new PlayingSound(this, SoundGroup.Effects, place, number);
    }

    /// <summary>Plays an effect that is made while it plays, such as one that <c>Shvlchck.SoundMaking</c> makes.</summary>
    /// <remarks>
    /// Keep what this returns for an effect that goes on, because only that can stop it. Such an effect fades in within a hundredth
    /// of a second.
    /// </remarks>
    /// <param name="effect">What makes the sound. It must not be playing already.</param>
    /// <param name="volume">How loud it is, from 0 for silent to 1 for as loud as it was made.</param>
    /// <param name="pan">Where it is, from -1 for only left to 1 for only right.</param>
    /// <param name="echo">The echo of the place where it is, or null for none.</param>
    /// <returns>The playing effect.</returns>
    /// <exception cref="ArgumentNullException">Thrown when there is no effect.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is outside its limits.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="MostLiveEffects"/> that go on are playing already, or <see cref="MostEchoes"/> other echoes are heard.
    /// </exception>
    public PlayingSound PlayEffect(LiveEffect effect, float volume = 1f, float pan = 0f, SoundEcho? echo = null)
    {
        ArgumentNullException.ThrowIfNull(effect);
        ThrowIfOutside(volume, 0f, 1f, nameof(volume));
        ThrowIfOutside(pan, -1f, 1f, nameof(pan));
        int place;
        long number;

        lock (access)
        {
            place = FindPlaceForLiveEffect();
            AddEcho(echo);
            number = NumberNextSound(liveEffectNumbers, place);
            liveEffects[place].Start(effect, volume, pan, echo, effectsVolume);
        }

        SoundStarted?.Invoke(
            new StartedSound(effect.Name, IsMusic: false, volume, pan, Pitch: 1f) { IsLoop = effect.GoesOn, Number = number });
        return new PlayingSound(this, SoundGroup.LiveEffects, place, number);
    }

    /// <summary>Plays a voice once, such as a line that <c>Shvlchck.Voices</c> speaks.</summary>
    /// <param name="voice">What makes the sound. It must not be playing already.</param>
    /// <param name="volume">How loud it is, from 0 for silent to 1 for as loud as it was made.</param>
    /// <param name="pan">Where it is, from -1 for only left to 1 for only right.</param>
    /// <param name="echo">The echo of the place where it is, or null for none.</param>
    /// <param name="musicDip">How the music gets quieter meanwhile, or null when it stays. A silent voice never changes the music.</param>
    /// <returns>The playing voice.</returns>
    /// <exception cref="ArgumentNullException">Thrown when there is no voice.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is outside its limits.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="MostEchoes"/> other echoes are heard.
    /// </exception>
    public PlayingSound PlayVoice(
        LiveSound voice, float volume = 1f, float pan = 0f, SoundEcho? echo = null, MusicDip? musicDip = null)
    {
        ArgumentNullException.ThrowIfNull(voice);
        ThrowIfOutside(volume, 0f, 1f, nameof(volume));
        ThrowIfOutside(pan, -1f, 1f, nameof(pan));
        int place;
        long number;

        lock (access)
        {
            AddEcho(echo);
            place = FindPlace(speakingVoices, voiceNumbers);
            speakingVoices[place].Start(voice, volume, pan, echo, volume > 0f ? musicDip : null, voicesVolume);
            number = NumberNextSound(voiceNumbers, place);
        }

        SoundStarted?.Invoke(new StartedSound(voice.Name, IsMusic: false, volume, pan, Pitch: 1f) { IsVoice = true, Number = number });
        return new PlayingSound(this, SoundGroup.Voices, place, number);
    }

    /// <summary>Plays an effect again and again until it is stopped, such as a motor or a rolling ball.</summary>
    /// <remarks>
    /// Keep what this returns, because only that can change or stop it. It fades in within a hundredth of a second.<br/>
    /// Start it once, not in every step.<br/>
    /// When the file has loop points, only the part between them repeats, after everything before it was played once.
    /// </remarks>
    /// <param name="sound">The sound. The end of what repeats should fit to its beginning.</param>
    /// <param name="volume">How loud it is, from 0 for silent to 1 for as loud as in the file.</param>
    /// <param name="pan">Where it is, from -1 for only left to 1 for only right.</param>
    /// <param name="pitch">
    /// How fast it is played, from <see cref="LowestPitch"/> to <see cref="HighestPitch"/>. 1 is as in the file.
    /// </param>
    /// <param name="echo">The echo of the place where it is, or null for none.</param>
    /// <returns>The playing sound.</returns>
    /// <exception cref="ArgumentNullException">Thrown when there is no sound.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is outside its limits.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="MostLoops"/> are playing already and none of them is fading out, or <see cref="MostEchoes"/> other echoes
    /// are heard.
    /// </exception>
    public SoundLoop PlayLoop(Sound sound, float volume = 1f, float pan = 0f, float pitch = 1f, SoundEcho? echo = null)
    {
        ArgumentNullException.ThrowIfNull(sound);
        ThrowIfOutside(volume, 0f, 1f, nameof(volume));
        ThrowIfOutside(pan, -1f, 1f, nameof(pan));
        ThrowIfOutside(pitch, LowestPitch, HighestPitch, nameof(pitch));
        Voice voice;
        StartedSound started;

        lock (access)
        {
            AddEcho(echo);
            int place = FindPlaceForLoop();
            voice = loops[place];
            NumberNextSound(loopNumbers, place);
            voice.Start(sound, volume, pan, pitch, loops: true, effectsVolume, echo);
            voice.FadeIn();
            started = new StartedSound(sound.Name, IsMusic: false, volume, pan, pitch) { IsLoop = true, Number = lastSoundNumber };
        }

        SoundStarted?.Invoke(started);
        return new SoundLoop(voice, started, access, SoundStopped);
    }

    /// <summary>Plays music, again and again, until <see cref="StopMusic"/> is called or other music starts.</summary>
    /// <remarks>
    /// If the same music is already playing, it goes on, and only its volume changes.<br/>
    /// When the file has loop points, only the part between them repeats. An intro before it is played once.
    /// </remarks>
    /// <param name="sound">The music. The end of what repeats should fit to its beginning.</param>
    /// <param name="volume">How loud it is, from 0 for silent to 1 for as loud as in the file.</param>
    /// <param name="fadeSeconds">
    /// How long it fades in while the music before it fades out, from 0 for a quick change to <see cref="LongestMusicFade"/>.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the volume is not from 0 to 1, or the time is outside its limits.
    /// </exception>
    public void PlayMusic(Sound sound, float volume = 1f, float fadeSeconds = 0f)
    {
        ArgumentNullException.ThrowIfNull(sound);
        ThrowIfOutside(volume, 0f, 1f, nameof(volume));
        ThrowIfOutside(fadeSeconds, 0f, LongestMusicFade, nameof(fadeSeconds));

        long numberOfOldMusic;
        long numberOfNewMusic;

        lock (access)
        {
            if (music[currentMusic].Plays(sound))
            {
                music[currentMusic].ChangeVolume(volume);
                return;
            }

            numberOfOldMusic = StopCurrentMusic(fadeSeconds);
            StartMusic(sound, volume, fadeSeconds);
            lastSoundNumber++;
            currentMusicNumber = lastSoundNumber;
            numberOfNewMusic = lastSoundNumber;
        }

        TellThatMusicStopped(numberOfOldMusic);
        SoundStarted?.Invoke(
            new StartedSound(sound.Name, IsMusic: true, volume, Pan: 0f, Pitch: 1f) { Number = numberOfNewMusic });
    }

    /// <summary>Plays music that is made while it plays, until <see cref="StopMusic"/> is called or other music starts.</summary>
    /// <remarks>
    /// If the same music is already playing, it goes on, and only its volume changes. If it was stopped, or other music took its place,
    /// it goes on from there.<br/>
    /// At full volume, and as long as no other sound plays, the speakers get exactly the samples of the music.
    /// </remarks>
    /// <param name="music">The music, such as a <c>SongPlayer</c>.</param>
    /// <param name="volume">How loud it is, from 0 for silent to 1 for as loud as it was made.</param>
    /// <param name="fadeSeconds">
    /// How long it fades in while the music before it fades out, from 0 for a quick change to <see cref="LongestMusicFade"/>.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the volume is not from 0 to 1, or the time is outside its limits.
    /// </exception>
    public void PlayMusic(LiveMusic music, float volume = 1f, float fadeSeconds = 0f)
    {
        ArgumentNullException.ThrowIfNull(music);
        ThrowIfOutside(volume, 0f, 1f, nameof(volume));
        ThrowIfOutside(fadeSeconds, 0f, LongestMusicFade, nameof(fadeSeconds));

        long numberOfOldMusic;
        long numberOfNewMusic;

        lock (access)
        {
            if (liveMusic[currentLiveMusic].Plays(music))
            {
                liveMusic[currentLiveMusic].ChangeVolume(volume);
                return;
            }

            numberOfOldMusic = StopCurrentMusic(fadeSeconds, next: music);
            StartLiveMusic(music, volume, fadeSeconds);
            lastSoundNumber++;
            currentMusicNumber = lastSoundNumber;
            numberOfNewMusic = lastSoundNumber;
        }

        TellThatMusicStopped(numberOfOldMusic);
        SoundStarted?.Invoke(
            new StartedSound(music.Name, IsMusic: true, volume, Pan: 0f, Pitch: 1f) { Number = numberOfNewMusic });
    }

    /// <summary>Stops the music. Without music, this does nothing.</summary>
    public void StopMusic()
    {
        long number;

        lock (access)
        {
            number = StopCurrentMusic(fadeSeconds: 0f);
        }

        TellThatMusicStopped(number);
    }

    /// <summary>Plays an effect once that comes from a place. <see cref="Space"/> exists when this is called.</summary>
    internal PlayingSound PlayPlacedEffect(Sound sound, in SoundPlace soundPlace, float volume, float pitch)
    {
        ArgumentNullException.ThrowIfNull(sound);
        ThrowIfOutside(volume, 0f, 1f, nameof(volume));
        ThrowIfOutside(pitch, LowestPitch, HighestPitch, nameof(pitch));
        int place;
        long number;

        lock (access)
        {
            place = FindPlace(effects, effectNumbers);
            number = NumberNextSound(effectNumbers, place);
            SoundWay way = StartWay(SoundGroup.Effects, place, number, soundPlace, volume);
            effects[place].Start(sound, newVolume: 1f, newPan: 0f, pitch, loops: false, effectsVolume, way: way);
        }

        return TellThatStarted(new StartedSound(sound.Name, IsMusic: false, volume, Pan: 0f, pitch) { Number = number }, SoundGroup.Effects, place);
    }

    /// <summary>Plays an effect that is made while it plays and comes from a place.</summary>
    internal PlayingSound PlayPlacedEffect(LiveEffect effect, in SoundPlace soundPlace, float volume)
    {
        ArgumentNullException.ThrowIfNull(effect);
        ThrowIfOutside(volume, 0f, 1f, nameof(volume));
        int place;
        long number;

        lock (access)
        {
            place = FindPlaceForLiveEffect();
            number = NumberNextSound(liveEffectNumbers, place);
            SoundWay way = StartWay(SoundGroup.LiveEffects, place, number, soundPlace, volume);
            liveEffects[place].Start(effect, newVolume: 1f, newPan: 0f, echo: null, effectsVolume, way);
        }

        StartedSound started = new(effect.Name, IsMusic: false, volume, Pan: 0f, Pitch: 1f) { IsLoop = effect.GoesOn, Number = number };
        return TellThatStarted(started, SoundGroup.LiveEffects, place);
    }

    /// <summary>Plays an effect again and again that comes from a place.</summary>
    internal PlayingSound PlayPlacedLoop(Sound sound, in SoundPlace soundPlace, float volume, float pitch)
    {
        ArgumentNullException.ThrowIfNull(sound);
        ThrowIfOutside(volume, 0f, 1f, nameof(volume));
        ThrowIfOutside(pitch, LowestPitch, HighestPitch, nameof(pitch));
        int place;
        long number;

        lock (access)
        {
            place = FindPlaceForLoop();
            number = NumberNextSound(loopNumbers, place);
            SoundWay way = StartWay(SoundGroup.Loops, place, number, soundPlace, volume);
            loops[place].Start(sound, newVolume: 1f, newPan: 0f, pitch, loops: true, effectsVolume, way: way);
            loops[place].FadeIn();
        }

        StartedSound started = new(sound.Name, IsMusic: false, volume, Pan: 0f, pitch) { IsLoop = true, Number = number };
        return TellThatStarted(started, SoundGroup.Loops, place);
    }

    /// <summary>Changes a sound that has a place. When it is over, this does nothing.</summary>
    /// <exception cref="InvalidOperationException">Thrown when it was played without a place.</exception>
    internal void ChangeWay<TValue>(in PlayingSound sound, TValue value, Action<SoundWay, TValue> change)
    {
        lock (access)
        {
            if (IsStillPlaying(sound))
            {
                change(FindWay(sound), value);
            }
        }
    }

    /// <summary>Changes the pitch of a sound that has a place. One from a file is read faster or slower, as every loop is.</summary>
    internal void ChangePitch(in PlayingSound sound, float pitch)
    {
        ThrowIfOutside(pitch, LowestPitch, HighestPitch, nameof(pitch));

        lock (access)
        {
            if (!IsStillPlaying(sound))
            {
                return;
            }

            SoundWay way = FindWay(sound);

            switch (sound.Group)
            {
                case SoundGroup.Effects:
                    effects[sound.Place].ChangePitch(pitch);
                    break;
                case SoundGroup.Loops:
                    loops[sound.Place].ChangePitch(pitch);
                    break;
                default:
                    way.ChangePitch(pitch);
                    break;
            }
        }
    }

    /// <summary>Makes the next part of what is heard. The sound device calls this on its own thread.</summary>
    /// <param name="output">Gets left and right samples in turns, from -1 to 1. What was in it is replaced.</param>
    internal void Mix(Span<float> output)
    {
        output.Clear();

        lock (access)
        {
            while (output.Length > 0)
            {
                Span<float> part = output[..Math.Min(output.Length, LongestPart)];
                MixPart(part);
                finalVolume.Apply(part, isSilenced ? 0f : MainVolume);
                output = output[part.Length..];
            }
        }
    }

    /// <summary>Says how much of an effect or a voice was played, or null when it is over.</summary>
    internal float? FindSecondsPlayed(in PlayingSound sound)
    {
        lock (access)
        {
            if (!IsStillPlaying(sound))
            {
                return null;
            }

            return (float)(sound.Group switch
            {
                SoundGroup.Voices => speakingVoices[sound.Place].SecondsPlayed,
                SoundGroup.LiveEffects => liveEffects[sound.Place].SecondsPlayed,
                SoundGroup.Loops => loops[sound.Place].SecondsPlayed,
                _ => effects[sound.Place].SecondsPlayed,
            });
        }
    }

    /// <summary>Says whether an effect or a voice was told to stop and is still heard.</summary>
    internal bool IsFadingOut(in PlayingSound sound)
    {
        lock (access)
        {
            return IsStillPlaying(sound) && IsStopping(sound);
        }
    }

    /// <summary>Lets an effect or a voice fade out. One that fades already goes on with that, unless it has to hurry.</summary>
    /// <param name="sound">The sound.</param>
    /// <param name="fadeSeconds">How long it takes.</param>
    /// <param name="hurries">True to change a fade that has begun, such as when something else begins in its place.</param>
    internal void Stop(in PlayingSound sound, float fadeSeconds, bool hurries = false)
    {
        lock (access)
        {
            if (!IsStillPlaying(sound))
            {
                return;
            }

            if (IsStopping(sound) && !hurries)
            {
                return;
            }

            switch (sound.Group)
            {
                case SoundGroup.Voices:
                    speakingVoices[sound.Place].Stop(fadeSeconds);
                    break;
                case SoundGroup.LiveEffects:
                    liveEffects[sound.Place].Stop(fadeSeconds);
                    break;
                case SoundGroup.Loops:
                    loops[sound.Place].Stop(fadeSeconds);
                    break;
                default:
                    effects[sound.Place].Stop(fadeSeconds);
                    break;
            }
        }

        SoundStopped?.Invoke(sound.Number);
    }

    /// <summary>Ends a voice at once, so that what makes it can be used again.</summary>
    internal void CutVoice(in PlayingSound voice)
    {
        lock (access)
        {
            if (IsStillPlaying(voice))
            {
                speakingVoices[voice.Place].Cut();
            }
        }
    }

    /// <summary>Ends an effect that is made while it plays at once, so that what makes it can be used again.</summary>
    internal void CutLiveEffect(in PlayingSound effect)
    {
        lock (access)
        {
            if (IsStillPlaying(effect))
            {
                liveEffects[effect.Place].Cut();
            }
        }
    }

    /// <summary>Also refuses a value that is not a number.</summary>
    internal static void ThrowIfOutside(float value, float lowest, float highest, string name)
    {
        if (!(value >= lowest && value <= highest))
        {
            throw new ArgumentOutOfRangeException(name, value, $"{name} must be from {lowest} to {highest}.");
        }
    }

    private static Voice[] CreateVoices(int count)
    {
        return [.. Enumerable.Range(0, count).Select(_ => new Voice())];
    }

    /// <summary>Finds a place that is free, or else the one whose sound started first.</summary>
    private static int FindPlace<TVoice>(TVoice[] voices, long[] numbers)
        where TVoice : IMixedVoice
    {
        int oldest = 0;

        for (int index = 0; index < voices.Length; index++)
        {
            if (!voices[index].IsPlaying)
            {
                return index;
            }

            if (numbers[index] < numbers[oldest])
            {
                oldest = index;
            }
        }

        return oldest;
    }

    /// <summary>Many loud sounds together are more than the speakers can play. Cutting them off would crackle.</summary>
    /// <param name="sample">All sounds together.</param>
    /// <param name="loudestUnchanged">Where the bending begins, up to 1.</param>
    private static float Limit(float sample, float loudestUnchanged)
    {
        float size = MathF.Abs(sample);

        if (size <= loudestUnchanged)
        {
            return sample;
        }

        float room = 1f - loudestUnchanged;
        float excess = room > 0f ? room * MathF.Tanh((size - loudestUnchanged) / room) : 0f;
        return MathF.CopySign(loudestUnchanged + excess, sample);
    }

    private void MixPart(Span<float> output)
    {
        Span<float> volumes = groupVolumes.AsSpan(0, output.Length / ChannelCount);
        volumes.Fill(effectsVolume);
        space?.BeginPart(effectsVolume, volumes.Length);
        AddVoices(effects, volumes, output);
        AddVoices(loops, volumes, output);
        AddVoices(liveEffects, volumes, output);
        space?.AddEcho(output);

        // Looked at before the voices go on, so that also the last part of a line counts.
        MusicDip? dip = FindQuietest(FindMusicDip(), space?.StepBackDip);
        volumes.Fill(voicesVolume);
        AddVoices(speakingVoices, volumes, output);
        echoes.AddTo(output);
        space?.Finish(output);

        musicDipper.Fill(volumes, musicVolume, dip);
        AddVoices(music, volumes, output);
        AddLiveMusic(volumes, output);
    }

    private void AddVoices<TVoice>(TVoice[] voices, ReadOnlySpan<float> volumes, Span<float> output)
        where TVoice : IMixedVoice
    {
        foreach (TVoice voice in voices)
        {
            if (voice.Way is SoundWay way && voice.IsPlaying)
            {
                way.AddTo(voice, space!, output);
            }
            else if (voice.Echo is SoundEcho echo && voice.IsPlaying)
            {
                AddEchoingVoice(voice, echo, volumes, output);
            }
            else
            {
                voice.AddTo(output, volumes);
            }
        }
    }

    private void AddEchoingVoice(IMixedVoice voice, SoundEcho echo, ReadOnlySpan<float> volumes, Span<float> output)
    {
        Span<float> alone = echoingSamples.AsSpan(0, output.Length);
        alone.Clear();
        voice.AddTo(alone, volumes);
        echo.Hear(alone);

        for (int index = 0; index < output.Length; index++)
        {
            output[index] += alone[index];
        }
    }

    private void AddEcho(SoundEcho? echo)
    {
        if (echo is not null)
        {
            echoes.Add(echo);
        }
    }

    /// <summary>Finds what the voices that speak now do to the music. Of several, the one with the quietest music counts.</summary>
    private MusicDip? FindMusicDip()
    {
        MusicDip? quietest = null;

        if (voicesVolume == 0f)
        {
            return null;
        }

        foreach (LiveSoundVoice voice in speakingVoices)
        {
            if (voice.IsPlaying)
            {
                quietest = FindQuietest(quietest, voice.MusicDip);
            }
        }

        return quietest;
    }

    private static MusicDip? FindQuietest(MusicDip? one, MusicDip? other)
    {
        return other is null || one?.Volume <= other.Volume ? one : other;
    }

    /// <summary>Gives the next number to the sound that starts in a place.</summary>
    private long NumberNextSound(long[] numbers, int place)
    {
        lastSoundNumber++;
        numbers[place] = lastSoundNumber;
        return lastSoundNumber;
    }

    /// <summary>Gets the way of a sound that starts ready.</summary>
    private SoundWay StartWay(SoundGroup group, int place, long number, in SoundPlace soundPlace, float volume)
    {
        SoundWay way = space!.GetWay(group, place);
        way.Start(number, soundPlace, volume);
        return way;
    }

    private bool IsStillPlaying(in PlayingSound sound)
    {
        return sound.Group switch
        {
            SoundGroup.Voices => voiceNumbers[sound.Place] == sound.Number && speakingVoices[sound.Place].IsPlaying,
            SoundGroup.LiveEffects => liveEffectNumbers[sound.Place] == sound.Number && liveEffects[sound.Place].IsPlaying,
            SoundGroup.Loops => loopNumbers[sound.Place] == sound.Number && loops[sound.Place].IsPlaying,
            _ => effectNumbers[sound.Place] == sound.Number && effects[sound.Place].IsPlaying,
        };
    }

    private bool IsStopping(in PlayingSound sound)
    {
        return sound.Group switch
        {
            SoundGroup.Voices => speakingVoices[sound.Place].IsStopping,
            SoundGroup.LiveEffects => liveEffects[sound.Place].IsStopping,
            SoundGroup.Loops => loops[sound.Place].IsStopping,
            _ => effects[sound.Place].IsStopping,
        };
    }

    /// <summary>Adds the live music to the other sounds, and makes sure that the result is not too loud.</summary>
    /// <remarks>
    /// Live music has its loud samples bent already, and bending them again would change how it sounds. So a sample of it that
    /// is alone stays as it is. Where another sound joins in, the bending begins at the sample of the live music instead of
    /// <see cref="LoudestUnchanged"/>. The quieter the other sound is, the less is changed, so nothing jumps when it begins or
    /// ends.
    /// </remarks>
    /// <param name="volumes">The volume of all music, for each pair of samples.</param>
    /// <param name="output">Has the other sounds, and gets the result.</param>
    private void AddLiveMusic(ReadOnlySpan<float> volumes, Span<float> output)
    {
        // Older live music that fades out counts as another sound, because two songs together can be too loud.
        for (int index = 0; index < liveMusic.Length; index++)
        {
            if (index != currentLiveMusic)
            {
                liveMusic[index].AddTo(output, volumes);
            }
        }

        Span<float> live = liveSamples.AsSpan(0, output.Length);
        live.Clear();
        liveMusic[currentLiveMusic].AddTo(live, volumes);

        for (int index = 0; index < output.Length; index++)
        {
            float loudestUnchanged = Math.Clamp(MathF.Abs(live[index]), LoudestUnchanged, 1f);
            output[index] = Limit(live[index] + output[index], loudestUnchanged);
        }
    }

    private void StartMusic(Sound sound, float volume, float fadeSeconds)
    {
        currentMusic = 0;

        for (int index = 1; index < music.Length; index++)
        {
            if (IsBetterToUse(music[index].IsPlaying, music[index].Loudness, music[currentMusic].IsPlaying, music[currentMusic].Loudness))
            {
                currentMusic = index;
            }
        }

        music[currentMusic].Start(sound, volume, newPan: 0f, newPitch: 1f, loops: true, musicVolume);

        if (fadeSeconds > 0f)
        {
            music[currentMusic].FadeIn(fadeSeconds);
        }
    }

    /// <summary>Starts live music, or lets it go on when it is still fading out, so that it is never played twice at once.</summary>
    private void StartLiveMusic(LiveMusic newMusic, float volume, float fadeSeconds)
    {
        currentLiveMusic = 0;

        for (int index = 0; index < liveMusic.Length; index++)
        {
            LiveVoice voice = liveMusic[index];
            LiveVoice best = liveMusic[currentLiveMusic];

            if (voice.Holds(newMusic))
            {
                currentLiveMusic = index;
                voice.Resume(volume, fadeSeconds);
                return;
            }

            if (IsBetterToUse(voice.IsPlaying, voice.Loudness, best.IsPlaying, best.Loudness))
            {
                currentLiveMusic = index;
            }
        }

        liveMusic[currentLiveMusic].Start(newMusic, volume, musicVolume, fadeSeconds);
    }

    /// <summary>
    /// Says whether new music should take one voice and not another one. A free one is best, and then the quietest one, because what
    /// it plays is cut off.
    /// </summary>
    private static bool IsBetterToUse(bool isPlaying, float loudness, bool isOtherPlaying, float otherLoudness)
    {
        return isPlaying == isOtherPlaying ? loudness < otherLoudness : !isPlaying;
    }

    /// <summary>
    /// Lets the music fade out. Older music that is still fading out has to hurry, so that there is always a voice for the next one.
    /// </summary>
    /// <param name="fadeSeconds">How long the music takes to fade out.</param>
    /// <param name="next">Music that will play next, and so must not hurry, or null.</param>
    /// <returns>The number of the music that this stops, or 0 when no music was playing.</returns>
    private long StopCurrentMusic(float fadeSeconds, LiveMusic? next = null)
    {
        foreach (Voice voice in music)
        {
            voice.Stop(voice.IsStopping ? 0f : fadeSeconds);
        }

        foreach (LiveVoice voice in liveMusic)
        {
            if (next is null || !voice.Holds(next))
            {
                voice.Stop(voice.IsStopping ? 0f : fadeSeconds);
            }
        }

        long number = currentMusicNumber;
        currentMusicNumber = 0;
        return number;
    }

    private SoundWay FindWay(in PlayingSound sound)
    {
        IMixedVoice voice = sound.Group switch
        {
            SoundGroup.Voices => speakingVoices[sound.Place],
            SoundGroup.LiveEffects => liveEffects[sound.Place],
            SoundGroup.Loops => loops[sound.Place],
            _ => effects[sound.Place],
        };
        return voice.Way
            ?? throw new InvalidOperationException("This sound was played without a place, so it cannot move. Play it with the Space of the mixer and a SoundPlace.");
    }

    private PlayingSound TellThatStarted(in StartedSound started, SoundGroup group, int place)
    {
        SoundStarted?.Invoke(started);
        return new PlayingSound(this, group, place, started.Number);
    }

    private void TellThatMusicStopped(long number)
    {
        if (number != 0)
        {
            SoundStopped?.Invoke(number);
        }
    }

    /// <summary>Finds a place that is free, or else the one whose effect started first, but never of one that has to go on.</summary>
    private int FindPlaceForLiveEffect()
    {
        int oldest = -1;

        for (int index = 0; index < liveEffects.Length; index++)
        {
            if (!liveEffects[index].IsPlaying)
            {
                return index;
            }

            if (!liveEffects[index].MustGoOn && (oldest < 0 || liveEffectNumbers[index] < liveEffectNumbers[oldest]))
            {
                oldest = index;
            }
        }

        return oldest >= 0
            ? oldest
            : throw new InvalidOperationException(
                $"{MostLiveEffects} effects that go on are playing, and more are not possible. Start each one once, not in every step, "
                    + "keep what PlayEffect returns, and call its Stop method at the end.");
    }

    /// <summary>Finds a place that is free, or else one whose loop only fades out.</summary>
    private int FindPlaceForLoop()
    {
        int place = Array.FindIndex(loops, voice => !voice.IsPlaying);

        if (place < 0)
        {
            place = Array.FindIndex(loops, voice => voice.IsStopping);
        }

        return place >= 0
            ? place
            : throw new InvalidOperationException(
                $"{MostLoops} loops are playing, and more are not possible. Keep the SoundLoop that PlayLoop returns, change that in "
                    + "every step instead of starting a new one, and call its Stop method at the end.");
    }
}
