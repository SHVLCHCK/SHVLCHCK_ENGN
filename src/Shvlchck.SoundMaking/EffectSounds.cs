// 270101_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Effects;

namespace Shvlchck.SoundMaking;

/// <summary>
/// Plays the sounds that effects wish for: WAV files, and sounds that are made while they play. <see cref="EffectFeel"/> does the other wishes.
/// </summary>
/// <remarks>
/// Call <see cref="Play"/> in each step, right after <see cref="EffectPlayer.Step"/>. A sound that goes on, such as rain, is not a sound of a
/// wish. Start it with <see cref="SoundMaker.Start(SoundRecipe, float, float, float, SoundEcho?)"/>.
/// </remarks>
/// <example>
/// <code>
/// effects.Step(seconds);
/// feel.Step(seconds, effects.Wishes);
/// sounds.Play(effects.Wishes);
/// </code>
/// </example>
public sealed class EffectSounds
{
    private const string MadeSoundExtension = ".json";

    private readonly GameData data;
    private readonly SoundMixer mixer;
    private readonly SoundMaker maker;
    private readonly Dictionary<string, Sound> files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SoundRecipe> recipes = new(StringComparer.Ordinal);

    /// <summary>Prepares to play sounds.</summary>
    /// <param name="data">The game's data, with the files of the sounds.</param>
    /// <param name="mixer">What plays them.</param>
    /// <param name="maker">What makes sounds. A game that has one already gives it here. Without it, this makes its own.</param>
    public EffectSounds(GameData data, SoundMixer mixer, SoundMaker? maker = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(mixer);

        this.data = data;
        this.mixer = mixer;
        this.maker = maker ?? new SoundMaker(mixer);
    }

    /// <summary>Loads a sound before it is needed, so that the first time takes no longer than the others.</summary>
    /// <param name="name">The file, as the effect names it.</param>
    /// <exception cref="ShvlchckException">Thrown when the file is missing or has a mistake.</exception>
    public void Prepare(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (IsMade(name))
        {
            _ = FindRecipe(name);
        }
        else
        {
            _ = FindFile(name);
        }
    }

    /// <summary>Plays the sounds among some wishes. All other wishes are left out.</summary>
    /// <param name="wishes">The wishes of the last step of the effects.</param>
    /// <param name="findPlace">
    /// Finds from where a sound is heard, or gives null for one that is heard everywhere the same. Without it, all of them are.
    /// </param>
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public void Play(ReadOnlySpan<EffectWish> wishes, Func<EffectWish, SoundPlace?>? findPlace = null)
    {
        foreach (ref readonly EffectWish wish in wishes)
        {
            if (wish is not { Kind: EffectWishKind.Sound, File: string name })
            {
                continue;
            }

            SoundPlace? place = findPlace?.Invoke(wish);

            if (IsMade(name))
            {
                PlayMade(FindRecipe(name), wish, place);
            }
            else
            {
                PlayFile(FindFile(name), wish, place);
            }
        }
    }

    private static bool IsMade(string name)
    {
        return name.EndsWith(MadeSoundExtension, StringComparison.OrdinalIgnoreCase);
    }

    private void PlayFile(Sound sound, in EffectWish wish, SoundPlace? place)
    {
        if (place is SoundPlace from)
        {
            mixer.Space.Play(sound, from, wish.Volume, wish.Pitch);
        }
        else
        {
            mixer.PlayEffect(sound, wish.Volume, pan: 0f, wish.Pitch);
        }
    }

    private void PlayMade(SoundRecipe recipe, in EffectWish wish, SoundPlace? place)
    {
        if (recipe.GoesOn)
        {
            return;
        }

        if (place is SoundPlace from)
        {
            maker.Play(recipe, from, wish.Volume);
        }
        else
        {
            maker.Play(recipe, wish.Volume, distance: wish.Distance);
        }
    }

    private Sound FindFile(string name)
    {
        if (!files.TryGetValue(name, out Sound? sound))
        {
            sound = Sound.Load(data, name);
            files.Add(name, sound);
        }

        return sound;
    }

    private SoundRecipe FindRecipe(string name)
    {
        if (!recipes.TryGetValue(name, out SoundRecipe? recipe))
        {
            recipe = SoundRecipe.Load(data, name);
            recipes.Add(name, recipe);
        }

        return recipe;
    }
}
