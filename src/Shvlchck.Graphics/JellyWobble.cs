// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>How something soft wobbles when it lands, is pushed or is hit. Draw it with a <see cref="Jelly"/>.</summary>
/// <remarks>
/// Call <see cref="Step"/> once in every step. It comes to rest by itself, and never gets flatter or longer than it can. It changes only the picture:
/// how large the thing is in the game stays the same. Runs with the same steps are always the same.
/// </remarks>
public sealed class JellyWobble
{
    /// <summary>No part of the wobbling goes farther than this, so that the picture never folds over itself.</summary>
    private const float Farthest = 0.45f;
    private const float SmallestMovement = 0.002f;

    /// <summary>The bend in the middle swings faster than the whole thing, as in real jelly.</summary>
    private const float BendsFaster = 1.7f;

    private Vector3 place;
    private Vector3 speed;
    private Vector3 shownBefore;
    private Vector3 shownNow;
    private PictureClock clock;

    /// <summary>Gets or sets how often it swings in one second.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not from 0.2 to 12.</exception>
    public float SwingsPerSecond
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 0.2f, nameof(SwingsPerSecond));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 12f, nameof(SwingsPerSecond));
            NumberCheck.ThrowIfNotFinite(value, nameof(SwingsPerSecond));
            field = value;
        }
    } = 2.6f;

    /// <summary>Gets or sets after how many seconds it swings only half as far.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float HalfSeconds
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(HalfSeconds));
            field = value;
        }
    } = 0.35f;

    /// <summary>Gets or sets how soft it is. 0 never moves, 1 is jelly, and more swings farther.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float Softness
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(Softness));
            field = value;
        }
    } = 1f;

    /// <summary>Gets or sets how many pictures it shows in one second, or 0 to move all the time.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number of at least 0.</exception>
    public float PicturesPerSecond
    {
        get;
        set
        {
            NumberCheck.ThrowIfBelowZero(value, nameof(PicturesPerSecond));
            field = value;
        }
    }

    /// <summary>Gets how much higher it is than at rest, as a part of its height. Below 0, it is flatter and wider.</summary>
    public float Stretch => place.X;

    /// <summary>Gets how far its top leans to the right, as a part of its height.</summary>
    public float Lean => place.Y;

    /// <summary>Gets how far its middle bends to the right, as a part of its height.</summary>
    public float Bend => place.Z;

    /// <summary>Gets whether it does not move now.</summary>
    public bool IsAtRest => place == Vector3.Zero && speed == Vector3.Zero;

    /// <summary>Lets it land, so that it gets flat and wide and swings back.</summary>
    /// <param name="fallSpeed">How fast it fell, in units of the world in one second.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the speed is not an ordinary number of at least 0.</exception>
    public void Land(float fallSpeed)
    {
        NumberCheck.ThrowIfBelowZero(fallSpeed, nameof(fallSpeed));
        Move(new Vector3(-0.55f * fallSpeed, 0f, 0f));
    }

    /// <summary>Lets it jump, so that it gets long and thin.</summary>
    /// <param name="jumpSpeed">How fast it goes up, in units of the world in one second.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the speed is not an ordinary number of at least 0.</exception>
    public void Jump(float jumpSpeed)
    {
        NumberCheck.ThrowIfBelowZero(jumpSpeed, nameof(jumpSpeed));
        Move(new Vector3(0.35f * jumpSpeed, 0f, 0f));
    }

    /// <summary>Pushes it to a side, so that its top swings.</summary>
    /// <param name="pushSpeed">How fast, in units of the world in one second. Above 0, it goes to the right.</param>
    /// <exception cref="ArgumentException">Thrown when the speed is not an ordinary number.</exception>
    public void Push(float pushSpeed)
    {
        NumberCheck.ThrowIfNotFinite(pushSpeed, nameof(pushSpeed));
        Move(new Vector3(0f, 0.6f * pushSpeed, 0.15f * pushSpeed));
    }

    /// <summary>Lets something hit it in its middle, so that it bends there and shakes all over.</summary>
    /// <param name="hitVelocity">How fast the hit comes, to the right and up, in units of the world in one second.</param>
    /// <exception cref="ArgumentException">Thrown when a part of the speed is not an ordinary number.</exception>
    public void Hit(Vector2 hitVelocity)
    {
        NumberCheck.ThrowIfNotFinite(hitVelocity, nameof(hitVelocity));
        Move(new Vector3((0.4f * hitVelocity.Y) + (0.2f * MathF.Abs(hitVelocity.X)), 0.25f * hitVelocity.X, 0.7f * hitVelocity.X));
    }

    /// <summary>Lets time go by. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the time is not an ordinary number of at least 0.</exception>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));

        if (!IsAtRest)
        {
            Swing(ref place.X, ref speed.X, SwingsPerSecond, stepSeconds);
            Swing(ref place.Y, ref speed.Y, SwingsPerSecond * 0.85f, stepSeconds);
            Swing(ref place.Z, ref speed.Z, SwingsPerSecond * BendsFaster, stepSeconds);
            StopWhenItIsStill();
        }

        if (clock.Step(stepSeconds, PicturesPerSecond))
        {
            shownBefore = PicturesPerSecond > 0f ? place : shownNow;
            shownNow = place;
        }
    }

    /// <summary>Stops it at once.</summary>
    public void Calm()
    {
        place = default;
        speed = default;
        shownBefore = default;
        shownNow = default;
    }

    /// <summary>Gives the stretch, the lean and the bend for a picture.</summary>
    internal Vector3 FindShown(float blend)
    {
        return Vector3.Lerp(shownBefore, shownNow, blend);
    }

    private void Move(Vector3 added)
    {
        speed += added * Softness;
    }

    /// <summary>Begins where another wobble is, such as when jelly turns to something harder while it wobbles.</summary>
    /// <param name="other">The other wobble.</param>
    public void ContinueFrom(JellyWobble other)
    {
        ArgumentNullException.ThrowIfNull(other);
        place = other.place;
        speed = other.speed;
        shownBefore = other.shownBefore;
        shownNow = other.shownNow;
        clock = other.clock;
    }

    /// <summary>Works out the swing exactly and not in small pieces, so a long step cannot make it fly apart.</summary>
    private void Swing(ref float where, ref float howFast, float swings, float stepSeconds)
    {
        float turns = MathF.Tau * swings;
        (float sine, float cosine) = MathF.SinCos(turns * stepSeconds);
        float left = MathF.Pow(0.5f, stepSeconds / HalfSeconds);
        float newPlace = ((where * cosine) + (howFast / turns * sine)) * left;
        howFast = Math.Clamp(((howFast * cosine) - (where * turns * sine)) * left, -Farthest * turns, Farthest * turns);
        where = newPlace;

        if (MathF.Abs(where) > Farthest)
        {
            where = MathF.CopySign(Farthest, where);
            howFast = MathF.Sign(howFast) == MathF.Sign(where) ? 0f : howFast;
        }
    }

    private void StopWhenItIsStill()
    {
        if (place.Length() < SmallestMovement && speed.Length() < SmallestMovement * MathF.Tau * SwingsPerSecond)
        {
            place = default;
            speed = default;
        }
    }
}
