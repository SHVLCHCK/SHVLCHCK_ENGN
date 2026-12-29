// 261229_code
// 261229_documentation
using Shvlchck.Audio;
using Shvlchck.Effects;
using Shvlchck.SoundMaking;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Plays what an effect sounds like while somebody looks at it: files, and sounds that are made while they play.</summary>
internal sealed class HeardSounds(SoundMixer mixer, EffectLibrary library)
{
    /// <summary>How long an old sound fades while the new one comes, when somebody drags a slider.</summary>
    private const float FadeSeconds = 0.15f;

    /// <summary>A new sound begins at most after so many steps, however fast a slider moves.</summary>
    private const int LeastStepsBetweenChanges = 12;

    private readonly SoundMaker maker = new(mixer);
    private readonly Dictionary<string, Sound> files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SoundRecipe> recipes = new(StringComparer.Ordinal);
    private EffectFile? heard;
    private SoundRecipe? recipe;
    private OngoingSound? ongoing;
    private PlayingSound once;
    private int stepsSinceChange = LeastStepsBetweenChanges;

    /// <summary>What goes on now, or null.</summary>
    public OngoingSound? Ongoing => ongoing;

    /// <summary>Plays everything that a stage lets one hear in this step.</summary>
    /// <param name="stage">The stage, or null when nothing is heard.</param>
    public void Step(EffectStage? stage)
    {
        if (stage is null)
        {
            Silence();
            return;
        }

        PlayWishes(stage.Wishes);
        PlayWishes(stage.WaterWishes);
        PlayWishes(stage.WeatherWishes);

        if (stage.NewSound is string soundOfChange)
        {
            PlayFile(soundOfChange, volume: 1f, pitch: 1f, distance: null);
        }

        PlayOwn(stage);
    }

    /// <summary>Lets everything fade that is made while it plays.</summary>
    public void Silence()
    {
        ongoing?.Stop(FadeSeconds);
        ongoing = null;
        once.Stop(FadeSeconds);
        heard = null;
        recipe = null;
    }

    /// <summary>Forgets all files, because somebody could have changed them.</summary>
    public void Forget()
    {
        files.Clear();
        recipes.Clear();
    }

    /// <summary>Plays the sound that belongs to the effect itself.</summary>
    private void PlayOwn(EffectStage stage)
    {
        stepsSinceChange = Math.Min(stepsSinceChange + 1, LeastStepsBetweenChanges);

        if (stage.HeardFile is not EffectFile file)
        {
            Silence();
            return;
        }

        bool isOther = heard is null || !IsSameSound(heard, file);

        if (isOther && stepsSinceChange >= LeastStepsBetweenChanges)
        {
            heard = file;
            recipe = new SoundRecipe(file.Name, file);
            stepsSinceChange = 0;
            ongoing?.Stop(FadeSeconds);
            ongoing = recipe.GoesOn ? maker.Start(recipe, share: stage.SoundShare) : null;
        }

        if (ongoing is not null)
        {
            ongoing.Share = stage.SoundShare;
        }
        else if (stage.BeginsSound)
        {
            // A slider can have moved since the last change was taken over.
            heard = file;
            recipe = new SoundRecipe(file.Name, file);
            PlayOnce(stage, recipe);
        }
    }

    private void PlayOnce(EffectStage stage, SoundRecipe played)
    {
        if (played.GoesOn)
        {
            return;
        }

        if (stage.ShowsTones)
        {
            // It is the same sound as in the picture.
            once.Stop(FadeSeconds);
            once = maker.PlayExactly(played, (uint)stage.Chance, TonesScene.FindVariation(stage.Chance));
        }
        else
        {
            once = maker.Play(played);
        }
    }

    private static bool IsSameSound(EffectFile one, EffectFile other)
    {
        bool hasSameMultipliers = !one.IsOnlyHeard || (one.Size, one.Speed, one.Strength) == (other.Size, other.Speed, other.Strength);
        return ReferenceEquals(one, other) || (one.Sound == other.Sound && one.IsOnlyHeard == other.IsOnlyHeard && hasSameMultipliers);
    }

    private void PlayWishes(ReadOnlySpan<EffectWish> wishes)
    {
        foreach (ref readonly EffectWish wish in wishes)
        {
            if (wish is { Kind: EffectWishKind.Sound, File: string name })
            {
                PlayFile(name, wish.Volume, wish.Pitch, wish.Distance);
            }
        }
    }

    private void PlayFile(string name, float volume, float pitch, float? distance)
    {
        if (!library.HasFile(name))
        {
            return;
        }

        if (!EffectShelf.IsMadeSound(name))
        {
            mixer.PlayEffect(FindFile(name), volume, pan: 0f, pitch);
        }
        else if (FindRecipe(name) is { GoesOn: false } found)
        {
            maker.Play(found, volume, distance: distance);
        }
    }

    private Sound FindFile(string name)
    {
        if (!files.TryGetValue(name, out Sound? sound))
        {
            sound = library.LoadSound(name);
            files.Add(name, sound);
        }

        return sound;
    }

    private SoundRecipe? FindRecipe(string name)
    {
        if (!recipes.TryGetValue(name, out SoundRecipe? found) && library.Find(name) is ShelfEffect effect)
        {
            found = new SoundRecipe(name, EffectText.Adjust(effect.Contents, effect.File.Style));
            recipes.Add(name, found);
        }

        return found;
    }
}
