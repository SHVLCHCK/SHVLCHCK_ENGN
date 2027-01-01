// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.TileMaps;

namespace Shvlchck.Platforming;

/// <summary>Somebody who runs and jumps through a tile map that is seen from the side.</summary>
/// <remarks>
/// Call <see cref="Step"/> or <see cref="Glide"/> once in each step of the game: <see cref="Step"/> when the player steers, and
/// <see cref="Glide"/> when something else carries the character, such as a push or a dash of a fight.<br/>
/// It only knows where somebody is and draws nothing. Below the map is nothing, so whoever falls into a pit goes on falling: look at
/// <see cref="Feet"/>, and make a new character where the game goes on. The same steps have the same result on every computer.
/// </remarks>
public sealed class PlatformerCharacter
{
    private readonly PlatformerSettings feel;
    private readonly TileBox box;
    private readonly JumpCurve jumpCurve;
    private readonly float stepSeconds;
    private readonly int stepsToJumpAfterEdge;
    private readonly int stepsToJumpBeforeLanding;

    private float speedRight;
    private float speedUp;

    /// <summary>How many steps ago the character walked off an edge, or null when no jump can follow from that.</summary>
    private int? stepsSinceEdge;

    /// <summary>How many steps ago the player pressed the button for a jump that has not happened yet, or null.</summary>
    private int? stepsSinceJumpPress;

    private bool isFirstStepOfJump;
    private bool isJumpCutShort;

    /// <summary>Whether something threw the character up, so the jump button does not change how high it gets.</summary>
    private bool isThrown;

    /// <summary>Creates somebody who stands or falls at a place and looks to the right.</summary>
    /// <param name="map">The map.</param>
    /// <param name="feel">How the character moves, from <see cref="PlatformerSettings.Load"/>.</param>
    /// <param name="feet">Where the feet are, in tiles from the lower left corner of the map. There must be room.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    /// <param name="movingLedges">Ledges that move and carry the character, or null for none. Move them before each step.</param>
    /// <exception cref="ArgumentException">Thrown when values of the feel do not fit together. The message says what to do.</exception>
    public PlatformerCharacter(
        TileMap map, PlatformerSettings feel, Vector2 feet, int stepsPerSecond, IReadOnlyList<MovingLedge>? movingLedges = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(feel);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepsPerSecond);

        if (feel.FindMistake(stepsPerSecond) is string mistake)
        {
            throw new ArgumentException(mistake, nameof(feel));
        }

        this.feel = feel;
        stepSeconds = 1f / stepsPerSecond;
        box = new TileBox(map, feel.Box.TilesWide, feel.Box.TilesHigh, feet, movingLedges);
        jumpCurve = new JumpCurve(feel.Jump, stepSeconds);
        stepsToJumpAfterEdge = CountSteps(feel.Helps.SecondsToJumpAfterEdge, stepsPerSecond);
        stepsToJumpBeforeLanding = CountSteps(feel.Helps.SecondsToJumpBeforeLanding, stepsPerSecond);
        PreviousFeet = Feet;
        IsOnGround = box.IsOnGround;
    }

    /// <summary>Gets the middle of the box's lower side, in tiles from the lower left corner of the map.</summary>
    public Vector2 Feet => box.BottomCenter;

    /// <summary>Gets where the feet were before the last step, for smooth drawing.</summary>
    public Vector2 PreviousFeet { get; private set; }

    /// <summary>Gets the speed in tiles per second. On a slope it is the speed to the side, and Y is 0.</summary>
    public Vector2 Velocity => new(speedRight, speedUp);

    /// <summary>Gets whether the character stands on something. A fight wants to know it too, see <c>Fighter.MoveTo</c>.</summary>
    public bool IsOnGround { get; private set; }

    /// <summary>Gets whether the character looks to the right, which is where it last wanted to run.</summary>
    public bool FacesRight { get; private set; } = true;

    /// <summary>Gets how far the last step went to the side, in tiles, without the way on which something else carried the character.</summary>
    public float WalkedDistance { get; private set; }

    /// <summary>Gets whether a jump began in the last step.</summary>
    public bool HasJumped { get; private set; }

    /// <summary>Gets whether the character went from the air to the ground in the last step.</summary>
    public bool HasLanded { get; private set; }

    /// <summary>Goes on for one step as the player steers: runs, jumps or falls.</summary>
    /// <param name="input">What the player wants. Give <c>default</c> while the player has no control.</param>
    /// <param name="speedShare">
    /// How much of the running speed is left. 1 is all of it, and with 0 the character comes to a stop. In a fight, give
    /// <c>Fighter.SpeedShare</c>.
    /// </param>
    public void Step(PlatformerInput input, float speedShare = 1f)
    {
        NumberCheck.ThrowIfNotFinite(input.Direction, nameof(input));
        NumberCheck.ThrowIfOutside(speedShare, 0f, float.MaxValue, nameof(speedShare));
        BeginStep();

        stepsSinceJumpPress = input.IsJumpPressed ? 0 : CountOn(stepsSinceJumpPress, stepsToJumpBeforeLanding);
        stepsSinceEdge = IsOnGround ? null : CountOn(stepsSinceEdge, stepsToJumpAfterEdge);

        if (stepsSinceJumpPress is not null)
        {
            TryToJumpOrDrop(wantsToDrop: input.Down >= feel.Jump.DownToDrop);
        }

        Run(input.Direction, speedShare);

        if (IsOnGround)
        {
            NoticeEdge();
        }
        else
        {
            RiseOrFall(input.IsJumpHeld);
        }
    }

    /// <summary>
    /// Goes for one step at a speed that has nothing to do with running, such as a push or a dash of a fight. Walls, the ground and
    /// ledges stop the character as always, and nothing pulls it down meanwhile, so it can also dash through the air. The next
    /// <see cref="Step"/> goes on from this speed, and the character falls again.
    /// </summary>
    /// <param name="velocity">How far to go in one second, in tiles. Y points up.</param>
    public void Glide(Vector2 velocity)
    {
        NumberCheck.ThrowIfNotFinite(velocity, nameof(velocity));
        BeginStep();
        ForgetJump();
        isThrown = true;
        WalkedDistance = 0f;
        IsOnGround &= velocity.Y <= 0f;
        speedRight = box.MoveSideways(velocity.X * stepSeconds, staysOnGround: IsOnGround) ? velocity.X : 0f;

        if (IsOnGround)
        {
            speedUp = 0f;
            IsOnGround = box.IsOnGround;
        }
        else
        {
            GlideThroughAir(velocity.Y);
        }
    }

    /// <summary>Throws the character up and to the side, whatever it was doing.</summary>
    /// <param name="tilesHigh">How high the feet get, in tiles.</param>
    /// <param name="speedToTheRight">The speed to the side, in tiles per second. To the left it is below 0.</param>
    /// <param name="canBeCutShort">Whether letting go of the jump button ends the way up early, as in a jump.</param>
    public void Throw(float tilesHigh, float speedToTheRight, bool canBeCutShort = false)
    {
        NumberCheck.ThrowIfBelowZero(tilesHigh, nameof(tilesHigh));
        NumberCheck.ThrowIfNotFinite(speedToTheRight, nameof(speedToTheRight));
        ForgetJump();
        IsOnGround = false;
        speedRight = speedToTheRight;
        speedUp = jumpCurve.GetSpeedForHeight(tilesHigh);
        isThrown = !canBeCutShort;
    }

    /// <summary>Moves the character a little to the side, without a change of its speed. A wall stops it as always.</summary>
    /// <param name="distance">How far, in tiles. To the left it is below 0.</param>
    public void Shift(float distance)
    {
        NumberCheck.ThrowIfNotFinite(distance, nameof(distance));
        box.MoveSideways(distance, staysOnGround: IsOnGround);
    }

    private static int CountSteps(float seconds, int stepsPerSecond)
    {
        return (int)MathF.Round(seconds * stepsPerSecond);
    }

    /// <summary>Counts one more step, and forgets what happened too long ago.</summary>
    private static int? CountOn(int? steps, int most)
    {
        return steps < most ? steps + 1 : null;
    }

    private void BeginStep()
    {
        PreviousFeet = Feet;
        HasJumped = false;
        HasLanded = false;
        FollowMovingLedges();
    }

    /// <summary>Whoever is thrown or carried no longer jumps, and cannot jump late from an edge that is far away by then.</summary>
    private void ForgetJump()
    {
        stepsSinceEdge = null;
        stepsSinceJumpPress = null;
        isFirstStepOfJump = false;
        isJumpCutShort = false;
    }

    /// <summary>The ledges have moved already, so this comes before everything that the character does.</summary>
    private void FollowMovingLedges()
    {
        if (IsOnGround)
        {
            box.RideMovingLedge();
        }

        if (speedUp <= 0f)
        {
            box.LiftOntoMovingLedge();
        }
    }

    private void TryToJumpOrDrop(bool wantsToDrop)
    {
        if (IsOnGround && wantsToDrop && box.TryDropThroughLedge())
        {
            IsOnGround = false;
            stepsSinceJumpPress = null;
        }
        else if (IsOnGround || stepsSinceEdge is not null)
        {
            IsOnGround = false;
            stepsSinceJumpPress = null;
            stepsSinceEdge = null;
            HasJumped = true;
            speedUp = jumpCurve.StartSpeed;
            isFirstStepOfJump = true;
            isJumpCutShort = false;
            isThrown = false;
        }
    }

    private void Run(float direction, float speedShare)
    {
        if (direction != 0f)
        {
            FacesRight = direction > 0f;
        }

        float nextSpeed = GetNextSpeed(direction * feel.Run.TilesPerSecond * speedShare);
        float distance = (speedRight + nextSpeed) / 2f * stepSeconds;
        float startX = Feet.X;
        speedRight = box.MoveSideways(distance, staysOnGround: IsOnGround) ? nextSpeed : 0f;
        WalkedDistance = Feet.X - startX;
    }

    private float GetNextSpeed(float wantedSpeed)
    {
        SpeedChange change = IsOnGround ? feel.Run.OnGround : feel.Run.InAir;

        if (speedRight * wantedSpeed < 0f)
        {
            return Approach(speedRight, 0f, change.SecondsToTurn);
        }

        bool isSpeedingUp = Math.Abs(wantedSpeed) > Math.Abs(speedRight);
        return Approach(speedRight, wantedSpeed, isSpeedingUp ? change.SecondsToFullSpeed : change.SecondsToStop);
    }

    /// <param name="speed">The speed now.</param>
    /// <param name="wantedSpeed">The speed to get closer to.</param>
    /// <param name="secondsForFullSpeed">How long it takes to change the speed by the full speed.</param>
    private float Approach(float speed, float wantedSpeed, float secondsForFullSpeed)
    {
        // Without any time, this is infinite, and the wanted speed is reached at once.
        float mostChange = feel.Run.TilesPerSecond / secondsForFullSpeed * stepSeconds;
        float change = wantedSpeed - speed;
        return Math.Abs(change) <= mostChange ? wantedSpeed : speed + (Math.Sign(change) * mostChange);
    }

    private void NoticeEdge()
    {
        if (!box.IsOnGround)
        {
            IsOnGround = false;
            stepsSinceEdge = 0;
        }
    }

    private void GlideThroughAir(float upSpeed)
    {
        speedUp = upSpeed;

        if (upSpeed > 0f)
        {
            if (!box.MoveUp(upSpeed * stepSeconds, feel.Helps.CornerNudgeTiles, Math.Sign(speedRight)))
            {
                speedUp = 0f;
            }
        }
        else if (!box.MoveDown(-upSpeed * stepSeconds) || box.IsOnGround)
        {
            Land();
        }
    }

    private void RiseOrFall(bool isJumpHeld)
    {
        // A jump that was pressed before landing can begin after the button was let go. It still counts as a tap.
        isJumpCutShort |= !isJumpHeld && !isFirstStepOfJump && !isThrown;
        isFirstStepOfJump = false;

        JumpStep step = jumpCurve.Advance(speedUp, isJumpCutShort);

        if (!box.MoveUp(step.Rise, feel.Helps.CornerNudgeTiles, Math.Sign(speedRight)))
        {
            speedUp = 0f;
            return;
        }

        speedUp = step.SpeedUp;

        if (!box.MoveDown(step.Fall))
        {
            Land();
        }
    }

    private void Land()
    {
        speedUp = 0f;
        IsOnGround = true;
        HasLanded = true;
    }
}
