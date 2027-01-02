// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Effects;

/// <summary>Does for a game what effects wish for: the view shakes, zooms and flashes, the gamepad vibrates, and the game stands still for a moment.</summary>
/// <remarks>
/// Call <see cref="Step"/> in each step, right after <see cref="EffectPlayer.Step"/>. While <see cref="IsFrozen"/> is true, the game leaves out
/// everything of its own in that step, but not the effects. Then call <see cref="Show"/> in each picture.<br/>
/// A freeze is counted in steps of the game and not in real time, and calm effects do not change it. So a recorded game with freezes plays the
/// same again. Sounds are left to <c>EffectSounds</c> in <c>Shvlchck.SoundMaking</c>.
/// </remarks>
public sealed class EffectFeel
{
    private readonly ViewShake shake = new();
    private readonly ViewFlash flash = new();
    private float frozenSeconds;
    private EffectWish zoom;
    private float zoomAge;
    private float previousZoomAge;
    private EffectWish blackAndWhite;
    private float blackAndWhiteLeft;

    /// <summary>Gets or sets whether the game may stand still. A game with several players at once should not.</summary>
    /// <remarks>It changes how a recorded game goes on, so it must not be a setting of the player unless the recording has it too.</remarks>
    public bool CanFreeze { get; set; } = true;

    /// <summary>Gets or sets what makes the gamepad vibrate, which is <c>devices.Vibration</c>, or null when the game lets it rest.</summary>
    public GamepadVibration? Vibration { get; set; }

    /// <summary>Gets whether the figures of the game stand still in this step.</summary>
    public bool IsFrozen { get; private set; }

    /// <summary>Goes on by one step, and begins what effects wished for in it.</summary>
    /// <param name="stepSeconds">The length of the step. With 0, everything stands still.</param>
    /// <param name="wishes">The wishes of the last step of the effects.</param>
    public void Step(float stepSeconds, ReadOnlySpan<EffectWish> wishes)
    {
        // Half a step is left out or added, so that a freeze has always the same number of steps.
        const float Half = 0.5f;
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        frozenSeconds = MathF.Max(frozenSeconds - stepSeconds, 0f);
        shake.Step(stepSeconds);
        flash.Step(stepSeconds);
        previousZoomAge = zoomAge;
        zoomAge = MathF.Min(zoomAge + stepSeconds, zoom.Seconds);
        blackAndWhiteLeft = MathF.Max(blackAndWhiteLeft - stepSeconds, 0f);

        foreach (ref readonly EffectWish wish in wishes)
        {
            Begin(wish);
        }

        IsFrozen = CanFreeze && frozenSeconds > stepSeconds * Half;
    }

    /// <summary>Changes a picture. Call it after <see cref="Frame.UseCamera"/> and before <see cref="Frame.UseEffects"/>.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="blend">How far the drawn moment is between the last two steps.</param>
    /// <param name="effects">The effects of light of the game, which get the flash and the black and white, or null to leave these out.</param>
    public void Show(Frame frame, float blend, WorldEffects? effects = null)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (shake.IsShaking)
        {
            frame.ShakeView(shake.GetOffset(blend));
        }

        float factor = 1f + GetZoom(blend);

        if (factor > 1f)
        {
            frame.ZoomView(factor, zoom.Place);
        }

        if (effects is not null)
        {
            effects.Flash = flash.GetColor(blend);
            effects.BlackAndWhite = blackAndWhiteLeft > 0f ? blackAndWhite.Strength : 0f;
            effects.IsBlackAndWhiteSwapped = blackAndWhite.IsSwapped;
        }
    }

    /// <summary>Ends everything at once, such as when the player goes to another area.</summary>
    public void Clear()
    {
        shake.Stop();
        flash.Stop();
        Vibration?.Stop();
        frozenSeconds = 0f;
        IsFrozen = false;
        zoom = default;
        zoomAge = 0f;
        previousZoomAge = 0f;
        blackAndWhiteLeft = 0f;
    }

    private void Begin(in EffectWish wish)
    {
        switch (wish.Kind)
        {
            case EffectWishKind.Shake:
                shake.Begin(wish.Strength, wish.Seconds);
                break;

            case EffectWishKind.Flash:
                flash.Begin(wish);
                break;

            // Two hits at once do not stop the game for twice as long.
            case EffectWishKind.Freeze:
                frozenSeconds = MathF.Max(frozenSeconds, wish.Seconds);
                break;

            case EffectWishKind.Zoom when wish.Strength > GetZoom(blend: 1f):
                zoom = wish;
                zoomAge = 0f;
                previousZoomAge = 0f;
                break;

            case EffectWishKind.Vibrate:
                Vibration?.Vibrate(wish.Strength, wish.QuickStrength, wish.Seconds);
                break;

            case EffectWishKind.BlackAndWhite:
                blackAndWhite = wish;
                blackAndWhiteLeft = wish.Seconds;
                break;
        }
    }

    /// <summary>Gives how much larger the view is. It jumps in at once and goes back softly.</summary>
    private float GetZoom(float blend)
    {
        float left = zoom.Seconds > 0f ? 1f - (float.Lerp(previousZoomAge, zoomAge, blend) / zoom.Seconds) : 0f;
        return zoom.Strength * left * left;
    }
}
