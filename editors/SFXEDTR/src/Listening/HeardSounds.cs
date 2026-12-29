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
    private readonly HearingPlace hearing = new(mixer.Space);
    private readonly Dictionary<string, Sound> files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SoundRecipe> recipes = new(StringComparer.Ordinal);
    private EffectFile? heard;
    private SoundRecipe? recipe;
    private OngoingSound? ongoing;
    private PlayingSound once;

    /// <summary>What goes on beside the sound of the effect, because a scene has more than one.</summary>
    private readonly List<OngoingSound> ofScene = [];
    private IReadOnlyList<SceneSound>? heardScene;
    private int stepsSinceChange = LeastStepsBetweenChanges;

    /// <summary>Whether what goes on comes from a place or through a filter. It cannot change while it plays.</summary>
    private bool ongoingHasPlace;

    /// <summary>The same for the last sound that plays once.</summary>
    private bool onceHasPlace;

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

        hearing.Listen(stage);
        PlayWishes(stage.Wishes);
        PlayWishes(stage.WaterWishes);
        PlayWishes(stage.WeatherWishes);

        if (stage.NewSound is string soundOfChange)
        {
            PlayFile(soundOfChange, volume: 1f, pitch: 1f, distance: null, place: null);
        }

        PlayOwn(stage);
        PlayScene(stage);
    }

    /// <summary>How many sounds of a scene go on beside the sound of the effect.</summary>
    public int SceneSoundCount => ofScene.Count;

    /// <summary>Lets everything fade that is made while it plays.</summary>
    public void Silence()
    {
        StopOwn();
        SilenceScene();
    }

    /// <summary>Forgets all files, because somebody could have changed them.</summary>
    public void Forget()
    {
        files.Clear();
        recipes.Clear();
    }

    /// <summary>Starts what is only heard in a scene, and lets it go on until another scene or nothing is heard.</summary>
    private void PlayScene(EffectStage stage)
    {
        IReadOnlyList<SceneSound> sounds = stage.SceneSounds;

        if (ReferenceEquals(sounds, heardScene) || (sounds.Count == 0 && heardScene is null))
        {
            return;
        }

        SilenceScene();
        heardScene = sounds;
        SoundPlace? place = hearing.FindPlaceInRoom(stage);

        foreach (SceneSound sound in sounds)
        {
            SoundRecipe played = new(sound.File.Name, sound.File);

            if (played.GoesOn)
            {
                ofScene.Add(Start(played, place, sound.Share));
            }
        }
    }

    private void SilenceScene()
    {
        foreach (OngoingSound sound in ofScene)
        {
            sound.Stop(FadeSeconds);
        }

        ofScene.Clear();
        heardScene = null;
    }

    private void StopOwn()
    {
        ongoing?.Stop(FadeSeconds);
        ongoing = null;
        once.Stop(FadeSeconds);
        heard = null;
        recipe = null;
        onceHasPlace = false;
    }

    /// <summary>Plays the sound that belongs to the effect itself.</summary>
    private void PlayOwn(EffectStage stage)
    {
        stepsSinceChange = Math.Min(stepsSinceChange + 1, LeastStepsBetweenChanges);

        if (stage.HeardFile is not EffectFile file)
        {
            StopOwn();
            return;
        }

        SoundPlace? place = hearing.FindPlaceOfEffect(stage, file);
        bool isOther = heard is null || !IsSameSound(heard, file) || (ongoing is not null && ongoingHasPlace != place.HasValue);

        if (isOther && stepsSinceChange >= LeastStepsBetweenChanges)
        {
            heard = file;
            recipe = new SoundRecipe(file.Name, file);
            stepsSinceChange = 0;
            ongoing?.Stop(FadeSeconds);
            ongoing = recipe.GoesOn ? Start(recipe, place, stage.SoundShare) : null;
            ongoingHasPlace = place.HasValue;
        }

        if (ongoing is not null)
        {
            ongoing.Share = stage.SoundShare;

            if (ongoingHasPlace && place is SoundPlace now)
            {
                ongoing.ChangePlace(now);
            }
        }
        else if (stage.BeginsSound)
        {
            // A slider can have moved since the last change was taken over.
            heard = file;
            recipe = new SoundRecipe(file.Name, file);
            PlayOnce(stage, recipe, place);
        }
        else if (onceHasPlace && place is SoundPlace now)
        {
            once.ChangePlace(now);
        }
    }

    private OngoingSound Start(SoundRecipe started, SoundPlace? place, float share)
    {
        return place is SoundPlace from ? maker.Start(started, from, share: share) : maker.Start(started, share: share);
    }

    private void PlayOnce(EffectStage stage, SoundRecipe played, SoundPlace? place)
    {
        if (played.GoesOn)
        {
            return;
        }

        if (stage.ShowsTones)
        {
            // It is the same sound as in the picture.
            once.Stop(FadeSeconds);
            once = maker.PlayExactly(played, (uint)stage.Chance, TonesScene.FindVariation(stage.Chance), place);
        }
        else
        {
            once = place is SoundPlace from ? maker.Play(played, from) : maker.Play(played);
        }

        onceHasPlace = place.HasValue;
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
                PlayFile(name, wish.Volume, wish.Pitch, wish.Distance, hearing.FindPlaceOfWish(wish));
            }
        }
    }

    private void PlayFile(string name, float volume, float pitch, float? distance, SoundPlace? place)
    {
        if (!library.HasFile(name))
        {
            return;
        }

        if (!EffectShelf.IsMadeSound(name))
        {
            PlayWavFile(FindFile(name), volume, pitch, place);
        }
        else if (FindRecipe(name) is { GoesOn: false } found)
        {
            PlayMadeSound(found, volume, distance, place);
        }
    }

    private void PlayWavFile(Sound sound, float volume, float pitch, SoundPlace? place)
    {
        if (place is SoundPlace from)
        {
            mixer.Space.Play(sound, from, volume, pitch);
        }
        else
        {
            mixer.PlayEffect(sound, volume, pan: 0f, pitch);
        }
    }

    private void PlayMadeSound(SoundRecipe played, float volume, float? distance, SoundPlace? place)
    {
        if (place is SoundPlace from)
        {
            maker.Play(played, from, volume);
        }
        else
        {
            maker.Play(played, volume, distance: distance);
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
