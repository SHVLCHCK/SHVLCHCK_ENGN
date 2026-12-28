// 261228_code
// 261228_documentation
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

    /// <summary>Play a sound file.</summary>
    Sound,
}

/// <summary>One wish of an effect. <see cref="EffectPlayer.Wishes"/> has those of the last step.</summary>
/// <param name="Kind">What the game should do. It decides which of the other values count.</param>
public readonly record struct EffectWish(EffectWishKind Kind)
{
    /// <summary>Gets how strong the shake or flash is at first: units of the world to each side, or the part of the picture that is covered.</summary>
    public float Strength { get; init; }

    /// <summary>Gets how long the shake or flash takes, in seconds.</summary>
    public float Seconds { get; init; }

    /// <summary>Gets the color of the flash.</summary>
    public Color Color { get; init; }

    /// <summary>Gets the sound file, or null for other wishes.</summary>
    public string? File { get; init; }

    /// <summary>Gets how loud the sound is, from 0 to 1.</summary>
    public float Volume { get; init; }

    /// <summary>Gets how high the sound is. 1 is as in the file.</summary>
    public float Pitch { get; init; }

    /// <summary>Gets where the effect is, such as to play the sound from there.</summary>
    public Vector3 Place { get; init; }
}
