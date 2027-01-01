// 270101_code
// 261230_documentation
using Shvlchck.Audio;
using Shvlchck.Battles;
using Shvlchck.Core;

namespace Shvlchck.BattleViews;

/// <summary>The files of the sounds of a battle, for data files.</summary>
public sealed record BattleSoundSettings
{
    /// <summary>Gets the sounds when an action begins, by its name.</summary>
    [DataValue("When an action begins, by its name.")]
    public required IReadOnlyDictionary<string, string> Actions { get; init; }

    /// <summary>Gets the sounds when something happens to somebody, by what it is.</summary>
    [DataValue("When something happens to somebody, by what it is, such as 'lostHealth'.")]
    public required IReadOnlyDictionary<string, string> Events { get; init; }
}

/// <summary>Plays the sounds of a battle when it shows what they belong to.</summary>
public sealed class BattleSounds
{
    private readonly SoundMixer mixer;
    private readonly Dictionary<string, Sound> soundsOfActions;
    private readonly Dictionary<string, Sound> soundsOfEvents;

    /// <summary>Loads the sounds.</summary>
    /// <param name="data">The game's data.</param>
    /// <param name="look">The files of the sounds.</param>
    /// <param name="mixer">What plays them.</param>
    /// <exception cref="ShvlchckException">Thrown when a sound is missing.</exception>
    public BattleSounds(GameData data, BattleSoundSettings look, SoundMixer mixer)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(mixer);

        this.mixer = mixer;
        soundsOfActions = look.Actions.ToDictionary(sound => sound.Key, sound => Sound.Load(data, sound.Value));
        soundsOfEvents = look.Events.ToDictionary(sound => sound.Key, sound => Sound.Load(data, sound.Value));
    }

    /// <summary>Plays the sound of something that began to show, if it has one. An action without one uses the sound for all actions.</summary>
    /// <param name="begun">What began, from <see cref="BattleShow.Begun"/>.</param>
    public void Play(in BattleEvent begun)
    {
        if ((begun.Kind == BattleEventKind.Acted && soundsOfActions.TryGetValue(begun.Name!, out Sound? sound))
            || soundsOfEvents.TryGetValue(BattleWords.ToKey(begun.Kind), out sound))
        {
            mixer.PlayEffect(sound);
        }
    }
}
