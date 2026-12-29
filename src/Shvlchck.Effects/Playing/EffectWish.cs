// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Effects;

/// <summary>What an effect would like the game to do. An effect never does it by itself, because only the game may change the game.</summary>
public enum EffectWishKind
{
    /// <summary>Shake the view, such as with <see cref="Graphics.ViewShake.Begin"/>.</summary>
    Shake,

    /// <summary>Let a color flash over the picture, such as with <see cref="ViewFlash.Begin(in EffectWish)"/>.</summary>
    Flash,

    /// <summary>Play a sound: a WAV file, or one that <c>Shvlchck.SoundMaking</c> makes from the file of an effect.</summary>
    Sound,

    /// <summary>Let the figures of the game stand still for some seconds, while effects go on. <see cref="EffectFeel"/> does it.</summary>
    Freeze,

    /// <summary>Show the world a little larger for a moment, such as with <see cref="Graphics.Frame.ZoomView"/>.</summary>
    Zoom,

    /// <summary>Show the world only in black and white for a moment, such as with <see cref="Graphics.WorldEffects.BlackAndWhite"/>.</summary>
    BlackAndWhite,

    /// <summary>Let the gamepad vibrate, such as with <see cref="GamepadVibration.Vibrate"/>.</summary>
    Vibrate,
}

/// <summary>One wish of an effect. <see cref="EffectPlayer.Wishes"/> has those of the last step.</summary>
/// <param name="Kind">What the game should do. It decides which of the other values count.</param>
public readonly record struct EffectWish(EffectWishKind Kind)
{
    /// <summary>
    /// Gets how strong it is at first: units of the world to each side for a shake, the part of the picture that is covered for a flash or for black
    /// and white, how much larger everything gets for a zoom, such as 0.05, and how strongly the slow
    /// motor runs for a vibration, from 0 to 1.
    /// </summary>
    public float Strength { get; init; }

    /// <summary>Gets how strongly the quick motor of the gamepad runs, from 0 to 1.</summary>
    public float QuickStrength { get; init; }

    /// <summary>Gets how long it takes, in seconds. A sound does not say it.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets whether black and white change places.</summary>
    public bool IsSwapped { get; init; }

    /// <summary>Gets the color of the flash.</summary>
    public Color Color { get; init; }

    /// <summary>Gets the sound file, or null for other wishes.</summary>
    public string? File { get; init; }

    /// <summary>Gets how loud the sound is, from 0 to 1.</summary>
    public float Volume { get; init; }

    /// <summary>Gets how high the sound is. 1 is as in the file.</summary>
    public float Pitch { get; init; }

    /// <summary>
    /// Gets how far away the lightning was, in units, or null for every other sound. Give it to <c>SoundMaker.Play</c>, and near and far
    /// thunder sound different.
    /// </summary>
    public float? Distance { get; init; }

    /// <summary>Gets where the effect is, such as to play the sound from there.</summary>
    public Vector3 Place { get; init; }
}
