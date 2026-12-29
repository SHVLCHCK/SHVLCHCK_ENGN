// 261229_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>
/// Makes sounds while they play: weather, water, fire, bangs, steps, hits, magic and rewards. A game makes one of these when it loads,
/// and uses it for all such sounds.
/// </summary>
/// <remarks>
/// Each sound is a little different each time, and never the same twice in a row. The same game with the same <c>seed</c> still sounds
/// the same in each run.<br/>
/// Everything it needs is made at the beginning. <see cref="Play"/> makes no garbage.
/// </remarks>
public sealed class SoundMaker
{
    /// <summary>The most sounds of one kind that go on at once, such as fires.</summary>
    public const int MostOngoingOfOneKind = 8;

    /// <summary>So many sounds of one kind that play once are heard at once. One more lets the oldest one fade out.</summary>
    public const int MostPlayingOfOneKind = 8;

    /// <summary>These play the ones that fade out, so that a new sound never has to cut off an old one.</summary>
    private const int Spares = 3;

    private readonly SoundMixer mixer;
    private readonly Lane[] lanes;
    private Chance chance;

    /// <param name="mixer">The mixer of the game.</param>
    /// <param name="seed">Another number lets each sound differ in another way.</param>
    /// <exception cref="ArgumentNullException">Thrown when there is no mixer.</exception>
    public SoundMaker(SoundMixer mixer, int seed = 0)
    {
        ArgumentNullException.ThrowIfNull(mixer);
        this.mixer = mixer;
        chance = new Chance(unchecked((uint)seed));
        lanes = [.. Enum.GetValues<SoundKind>().Select(kind =>
            new Lane(kind, SoundRules.GoesOn(kind) ? MostOngoingOfOneKind : MostPlayingOfOneKind + Spares))];
    }

    /// <summary>Plays a sound once, such as a step or thunder.</summary>
    /// <param name="recipe">What it is like.</param>
    /// <param name="volume">How loud it is, from 0 for silent to 1 for as loud as in the file.</param>
    /// <param name="pan">Where it is, from -1 for only left to 1 for only right.</param>
    /// <param name="share">
    /// How strong it is compared to the file, up to <see cref="OngoingSound.MostShare"/>. A harder step also sounds different, not only
    /// louder.
    /// </param>
    /// <param name="distance">
    /// How far away it happens, in meters, or null for what the file says. Only thunder, blasts and rockets use it, and
    /// <see cref="EffectWish.Distance"/> has it for the thunder of a weather.
    /// </param>
    /// <param name="echo">The echo of the place where it is, or null for none.</param>
    /// <returns>The playing sound. Only a game that wants to stop it early needs it.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the sound goes on until it is stopped. <see cref="Start"/> plays it.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is outside its limits.
    /// </exception>
    public PlayingSound Play(
        SoundRecipe recipe, float volume = 1f, float pan = 0f, float share = 1f, float? distance = null, SoundEcho? echo = null)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        if (recipe.GoesOn)
        {
            throw new ArgumentException($"{recipe.File} goes on until it is stopped. Play it with Start, and keep what that returns.", nameof(recipe));
        }

        CheckNumbers(volume, pan, share);

        if (distance is float meters && !(meters >= 0f && float.IsFinite(meters)))
        {
            throw new ArgumentOutOfRangeException(nameof(distance), distance, "distance must be 0 or more.");
        }

        Lane lane = lanes[(int)recipe.Kind];
        lane.LastVariation = FindVariation(lane.LastVariation);
        int place = lane.FindPlaceForNext(mixer);
        SoundGenerator generator = lane.Generators[place];
        generator.Begin(recipe.File, recipe.Settings, FindSeed(), lane.LastVariation, share, distance);
        PlayingSound sound = mixer.PlayEffect(generator, volume, pan, echo);
        lane.Remember(place, sound);
        return sound;
    }

    /// <summary>Plays one certain version of a sound that plays once. An editor uses it, to let one hear what it draws.</summary>
    /// <param name="recipe">What it is like.</param>
    /// <param name="seed">The same number gives the same samples.</param>
    /// <param name="variation">How it differs from the usual, from -1 to 1.</param>
    internal PlayingSound PlayExactly(SoundRecipe recipe, uint seed, float variation)
    {
        Lane lane = lanes[(int)recipe.Kind];
        int place = lane.FindPlaceForNext(mixer);
        SoundGenerator generator = lane.Generators[place];
        generator.Begin(recipe.File, recipe.Settings, seed, variation);
        PlayingSound sound = mixer.PlayEffect(generator, volume: 1f, pan: 0f, echo: null);
        lane.Remember(place, sound);
        return sound;
    }

    /// <summary>Begins a sound that goes on until it is stopped, such as rain or a fire.</summary>
    /// <remarks>Start it once, not in every step, and keep what this returns, because only that can change or stop it.</remarks>
    /// <param name="recipe">What it is like.</param>
    /// <param name="volume">How loud it is, from 0 for silent to 1 for as loud as in the file.</param>
    /// <param name="pan">Where it is, from -1 for only left to 1 for only right.</param>
    /// <param name="share">How much of it there is at first. <see cref="OngoingSound.Share"/> changes it later.</param>
    /// <param name="echo">The echo of the place where it is, or null for none.</param>
    /// <returns>The sound.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when the sound plays only once. <see cref="Play"/> plays it.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when one of the numbers is outside its limits.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <see cref="MostOngoingOfOneKind"/> sounds of this kind go on already.
    /// </exception>
    public OngoingSound Start(SoundRecipe recipe, float volume = 1f, float pan = 0f, float share = 1f, SoundEcho? echo = null)
    {
        ArgumentNullException.ThrowIfNull(recipe);

        if (!recipe.GoesOn)
        {
            throw new ArgumentException($"{recipe.File} plays only once. Play it with Play instead of Start.", nameof(recipe));
        }

        CheckNumbers(volume, pan, share);
        Lane lane = lanes[(int)recipe.Kind];
        int place = lane.FindFreePlace();

        if (place < 0)
        {
            throw new InvalidOperationException(
                $"{MostOngoingOfOneKind} sounds of the kind {recipe.Kind} go on, and more are not possible. Start each one once, not in "
                    + "every step, keep what Start returns, and call its Stop method at the end.");
        }

        SoundGenerator generator = lane.Generators[place];
        generator.Begin(recipe.File, recipe.Settings, FindSeed(), variation: 0f, share);
        PlayingSound sound = mixer.PlayEffect(generator, volume, pan, echo);
        lane.Remember(place, sound);
        return new OngoingSound(generator, sound, share);
    }

    private static void CheckNumbers(float volume, float pan, float share)
    {
        SoundMixer.ThrowIfOutside(volume, 0f, 1f, nameof(volume));
        SoundMixer.ThrowIfOutside(pan, -1f, 1f, nameof(pan));
        SoundMixer.ThrowIfOutside(share, 0f, OngoingSound.MostShare, nameof(share));
    }

    /// <summary>Gives a number from -1 to 1 that is well away from the last one, so that no two sounds in a row are alike.</summary>
    private float FindVariation(float last)
    {
        const float LeastDifference = 0.3f;
        float next = last + chance.Between(LeastDifference, 2f - LeastDifference);
        return next > 1f ? next - 2f : next;
    }

    private uint FindSeed()
    {
        return (uint)(chance.Next() * uint.MaxValue);
    }

    /// <summary>What makes the sounds of one kind, and what each of them plays.</summary>
    private sealed class Lane(SoundKind kind, int count)
    {
        private readonly PlayingSound[] sounds = new PlayingSound[count];

        public SoundGenerator[] Generators { get; } = [.. Enumerable.Range(0, count).Select(_ => SoundMaking.Generators.Create(kind))];

        public float LastVariation { get; set; }

        public void Remember(int place, PlayingSound sound)
        {
            sounds[place] = sound;
        }

        /// <summary>Finds a place that nobody uses, or gives -1.</summary>
        public int FindFreePlace()
        {
            return Array.FindIndex(sounds, sound => !sound.IsPlaying);
        }

        /// <summary>Finds a place for a sound that plays once. When many play already, the oldest one fades out to make room.</summary>
        public int FindPlaceForNext(SoundMixer mixer)
        {
            int free = -1;
            int freeCount = 0;
            int oldest = 0;

            for (int index = 0; index < sounds.Length; index++)
            {
                if (!sounds[index].IsPlaying)
                {
                    free = index;
                    freeCount++;
                }
                else if (!sounds[oldest].IsPlaying || sounds[index].Number < sounds[oldest].Number)
                {
                    oldest = index;
                }
            }

            if (freeCount == 0)
            {
                mixer.CutLiveEffect(sounds[oldest]);
                return oldest;
            }

            if (freeCount <= Spares)
            {
                LetOldestGo();
            }

            return free;
        }

        /// <summary>Lets the oldest sound go that does not fade out yet.</summary>
        private void LetOldestGo()
        {
            const float QuickFadeSeconds = 0.03f;
            int oldest = -1;

            for (int index = 0; index < sounds.Length; index++)
            {
                if (sounds[index].IsPlaying && !sounds[index].IsStopping && (oldest < 0 || sounds[index].Number < sounds[oldest].Number))
                {
                    oldest = index;
                }
            }

            if (oldest >= 0)
            {
                sounds[oldest].Stop(QuickFadeSeconds);
            }
        }
    }
}
