// 261228_code
// 261228_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Figures;

/// <summary>
/// Moves one large person: they breathe, blink, look at somebody, shift their weight, speak and feel. The eyes go first, the head follows,
/// then the body, and the hair comes last.
/// </summary>
/// <remarks>
/// Call <see cref="Step"/> in every step, and draw the person with a <see cref="FigurePicture"/>. For several people who look at each other,
/// come and go, use a <see cref="FigureGroup"/>, which does this for all of them. It makes no garbage.
/// </remarks>
public sealed class FigureMovement
{
    /// <summary>How fast the width of the mouth changes while somebody speaks, in changes each second. Two uneven numbers never repeat.</summary>
    private const float SlowMouthChange = 2.3f;
    private const float FastMouthChange = 3.7f;

    /// <summary>A mouth that is open this far already has its other width.</summary>
    private const float MouthOpenEnough = 0.3f;

    private readonly FigureMovementFile movement;
    private readonly FaceBook faces;
    private readonly RandomNumbers random;
    private readonly int stepsPerSecond;
    private readonly Blinking blinking;
    private readonly Swinging swinging;
    private readonly UnevenTimer weightTimer;
    private readonly UnevenTimer glanceTimer;

    private readonly BlendedValue headTurn;
    private readonly BlendedValue bodyTurn;
    private readonly BlendedValue lookX;
    private readonly BlendedValue lookY;
    private readonly BlendedValue lids;
    private readonly BlendedValue eyeSmile;
    private readonly BlendedValue browTilt;
    private readonly BlendedValue mouthCurve;
    private readonly BlendedValue mouthWidth;
    private readonly BlendedValue leftArm;
    private readonly BlendedValue rightArm;
    private readonly BlendedValue ears;
    private readonly BlendedValue weight;
    private readonly BlendedValue leaning;
    private readonly BlendedValue shoulders;
    private readonly BlendedValue breathHeight;
    private readonly BlendedValue nod;
    private readonly BlendedValue breath;
    private readonly BlendedValue walkingLift;

    private float breathPart;
    private float walkedPixels;
    private float speakingSeconds;
    private int stepsOfGlance;
    private float glanceSide;
    private int weightSide;

    /// <summary>Makes a person who stands still, without a feeling.</summary>
    /// <param name="figure">The pictures of the person.</param>
    /// <param name="faces">The faces of everybody.</param>
    /// <param name="person">The name of the person in the file with the faces. One who is not there has the faces of everybody.</param>
    /// <param name="movement">How much and how fast everybody moves.</param>
    /// <param name="random">
    /// Decides when they blink and shift their weight. Give each person their own, with their own seed, so that they do not blink together.
    /// </param>
    /// <param name="stepsPerSecond">How often <see cref="Step"/> is called in a second, as in the <c>game.json</c> of the game.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when there is not even one step in a second.</exception>
    public FigureMovement(
        FigureFile figure, FacesFile faces, string person, FigureMovementFile movement, RandomNumbers random, int stepsPerSecond)
    {
        ArgumentNullException.ThrowIfNull(figure);
        ArgumentNullException.ThrowIfNull(faces);
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(movement);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfLessThan(stepsPerSecond, 1);
        this.movement = movement;
        this.faces = new FaceBook(faces, person);
        this.random = random;
        this.stepsPerSecond = stepsPerSecond;
        Pictures = new PictureChoice(figure);
        blinking = new Blinking(movement.Blinking, random, stepsPerSecond);
        swinging = new Swinging(movement.Swinging, stepsPerSecond);
        FigureWaiting waiting = movement.Waiting;
        weightTimer = new UnevenTimer(random, waiting.LeastSecondsBetweenShifts, waiting.MostSecondsBetweenShifts, stepsPerSecond);
        glanceTimer = new UnevenTimer(random, waiting.LeastSecondsBetweenGlances, waiting.MostSecondsBetweenGlances, stepsPerSecond);
        breathPart = random.NextFloat();

        FigureDelays behind = movement.SecondsBehind;
        headTurn = CreateValue(behind.Head);
        bodyTurn = CreateValue(behind.Body);
        lookX = CreateValue(behind.Eyes);
        lookY = CreateValue(behind.Eyes);
        lids = CreateValue(behind.Face);
        eyeSmile = CreateValue(behind.Face);
        browTilt = CreateValue(behind.Face);
        BrowLift = CreateValue(behind.Face);
        mouthCurve = CreateValue(behind.Face);
        mouthWidth = CreateValue(behind.Face);
        leftArm = CreateValue(behind.Arms);
        rightArm = CreateValue(behind.Arms);
        ears = CreateValue(behind.Ears);
        Chin = CreateValue(behind.Head);
        HeadTilt = CreateValue(behind.Head);
        HeadForward = CreateValue(behind.Head);
        leaning = CreateValue(behind.Body);
        shoulders = CreateValue(behind.Body);
        breathHeight = CreateValue(behind.Body);
        weight = CreateValue(waiting.SecondsBehindShift);
        nod = CreateValue(behind.Head);

        // These two follow a curve that is soft already.
        breath = CreateValue(secondsBehind: 0f);
        walkingLift = CreateValue(secondsBehind: 0f);
    }

    /// <summary>Which picture each part shows.</summary>
    internal PictureChoice Pictures { get; }

    /// <summary>How far the brows are up, in pixels, like all numbers below.</summary>
    internal BlendedValue BrowLift { get; }

    /// <summary>How far the face is up.</summary>
    internal BlendedValue Chin { get; }

    /// <summary>How far the top of the head is to the right of where it belongs.</summary>
    internal BlendedValue HeadTilt { get; }

    /// <summary>How far the head is to the right of the neck.</summary>
    internal BlendedValue HeadForward { get; }

    /// <summary>Gives how far the shoulders are to the right of the hips.</summary>
    internal float GetLean(float blend)
    {
        return leaning.Get(blend) + weight.Get(blend);
    }

    /// <summary>Gives how far the shoulders are up.</summary>
    internal float GetShoulders(float blend)
    {
        return shoulders.Get(blend) + breath.Get(blend);
    }

    /// <summary>Gives how far the head is up because of the voice.</summary>
    internal float GetNod(float blend)
    {
        return nod.Get(blend);
    }

    /// <summary>Gives how far the whole person is up because of their steps. It is never above 0.</summary>
    internal float GetWalkingLift(float blend)
    {
        return walkingLift.Get(blend);
    }

    /// <summary>Gets which picture shows for a number, from 0. A test can see with it whether a mouth is open or a head has turned.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The picture, or 0 for a number that the figure file does not have.</returns>
    public int GetPicture(FigureValue value)
    {
        return Pictures.GetStep(value);
    }

    /// <summary>Gets how many pictures there are for a number.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The count from the figure file, or 1 for a number that it does not have.</returns>
    public int GetPictureCount(FigureValue value)
    {
        return Pictures.GetCount(value);
    }

    /// <summary>Moves for one step.</summary>
    /// <param name="goal">What the person does.</param>
    /// <param name="isAtOnce">True to be there at once, such as after the game jumped to another place.</param>
    /// <exception cref="ShvlchckException">Thrown when there is no face for the feeling.</exception>
    public void Step(in FigureGoal goal, bool isAtOnce = false)
    {
        Face face = faces.Get(goal.Feeling);
        float walk = Math.Clamp(goal.WalkSpeed / movement.Walking.FullSpeed, -1f, 1f);
        StepTurning(goal, face, walk, isAtOnce);
        StepFace(face, goal.MouthOpenness, isAtOnce);
        StepPosture(goal, face, walk, isAtOnce);
        StepHair(goal, isAtOnce);
    }

    private BlendedValue CreateValue(float secondsBehind)
    {
        return new BlendedValue(secondsBehind, stepsPerSecond);
    }

    private void StepTurning(in FigureGoal goal, Face face, float walk, bool isAtOnce)
    {
        FigureTurning turning = movement.Turning;

        // Whoever walks looks where they go.
        float standing = 1f - MathF.Abs(walk);
        float side = goal.LookX * MathF.Min(face.Attention, 1.5f);
        headTurn.MoveTo(Math.Clamp((side * turning.Head * standing) + walk, -1f, 1f), isAtOnce);
        float body = (goal.LookX * turning.Body) + (goal.ToMiddle * turning.BodyToMiddle);
        bodyTurn.MoveTo(Math.Clamp((body * standing) + walk, -1f, 1f), isAtOnce);

        StepGlance(isAtOnce);
        float eyes = stepsOfGlance > 0 ? glanceSide : (goal.LookX - headTurn.Value) * turning.Eyes * MathF.Min(face.Attention, 1f) * standing;
        lookX.MoveTo(Math.Clamp(eyes, -1f, 1f), isAtOnce);
        lookY.MoveTo(Math.Clamp(goal.LookY + face.LookUp, -1f, 1f), isAtOnce);

        Pictures.MoveTo(FigureValue.HeadTurn, headTurn.Value, isAtOnce);
        Pictures.MoveTo(FigureValue.BodyTurn, bodyTurn.Value, isAtOnce);
        Pictures.MoveTo(FigureValue.LookX, lookX.Value, isAtOnce);
        Pictures.MoveTo(FigureValue.LookY, lookY.Value, isAtOnce);
    }

    /// <summary>Lets the eyes wander for a moment now and then.</summary>
    private void StepGlance(bool isAtOnce)
    {
        stepsOfGlance = isAtOnce ? 0 : Math.Max(0, stepsOfGlance - 1);

        if (glanceTimer.Step() && !isAtOnce)
        {
            stepsOfGlance = (int)(movement.Waiting.SecondsOfGlance * stepsPerSecond);
            glanceSide = random.NextFloat(-1f, 1f);
        }
    }

    private void StepFace(Face face, float? mouthOpenness, bool isAtOnce)
    {
        blinking.Step();
        lids.MoveTo(face.Lids, isAtOnce);
        eyeSmile.MoveTo(face.EyeSmile, isAtOnce);
        browTilt.MoveTo(face.BrowTilt, isAtOnce);
        BrowLift.MoveTo(face.BrowLift, isAtOnce);
        mouthCurve.MoveTo(face.MouthCurve, isAtOnce);
        ears.MoveTo(face.Ears, isAtOnce);

        float open = mouthOpenness ?? 0f;
        speakingSeconds = mouthOpenness is null ? 0f : speakingSeconds + (1f / stepsPerSecond);
        float wave = (MathF.Sin(speakingSeconds * SlowMouthChange * MathF.Tau) + MathF.Sin(speakingSeconds * FastMouthChange * MathF.Tau)) / 2f;
        float change = wave * movement.Speaking.MouthWidth * MathF.Min(1f, open / MouthOpenEnough);
        mouthWidth.MoveTo(face.MouthWidth + change, isAtOnce);
        nod.MoveTo(open * movement.Speaking.Nod, isAtOnce);

        Pictures.MoveTo(FigureValue.Lids, lids.Value * (1f - blinking.Closedness), isAtOnce);
        Pictures.MoveTo(FigureValue.EyeSmile, eyeSmile.Value, isAtOnce);
        Pictures.MoveTo(FigureValue.BrowTilt, browTilt.Value, isAtOnce);
        Pictures.MoveTo(FigureValue.MouthCurve, mouthCurve.Value, isAtOnce);
        Pictures.MoveTo(FigureValue.MouthWidth, mouthWidth.Value, isAtOnce);
        Pictures.MoveTo(FigureValue.MouthOpen, open, isAtOnce);
        Pictures.MoveTo(FigureValue.Ears, ears.Value, isAtOnce);
    }

    private void StepPosture(in FigureGoal goal, Face face, float walk, bool isAtOnce)
    {
        // Leaning is toward somebody, so it changes its side together with the head and never jumps.
        float toward = Math.Clamp(headTurn.Value / MathF.Max(0.01f, movement.Turning.Head), -1f, 1f);
        HeadTilt.MoveTo(face.HeadTilt * toward, isAtOnce);
        HeadForward.MoveTo(face.HeadForward * toward, isAtOnce);
        leaning.MoveTo((face.Lean * toward) + (goal.IsCalm ? 0f : walk * movement.Walking.Lean), isAtOnce);
        shoulders.MoveTo(face.Shoulders, isAtOnce);
        Chin.MoveTo(face.Chin, isAtOnce);
        leftArm.MoveTo(face.LeftArm, isAtOnce);
        rightArm.MoveTo(face.RightArm, isAtOnce);
        Pictures.MoveTo(FigureValue.LeftArm, leftArm.Value, isAtOnce);
        Pictures.MoveTo(FigureValue.RightArm, rightArm.Value, isAtOnce);

        breathPart = (breathPart + (1f / (face.BreathSeconds * stepsPerSecond))) % 1f;
        breathHeight.MoveTo(face.BreathHeight, isAtOnce);
        breath.MoveTo(breathHeight.Value * (1f - MathF.Cos(breathPart * MathF.Tau)) / 2f, isAtOnce);

        if (weightTimer.Step())
        {
            // From one side to the other or to the middle, but never to where the weight is already.
            weightSide = weightSide == 0 ? (random.NextBool() ? 1 : -1) : random.NextBool() ? 0 : -weightSide;
        }

        weight.MoveTo(goal.IsCalm ? 0f : weightSide * movement.Waiting.Shift, isAtOnce);
        StepWalkingLift(goal, walk, isAtOnce);
    }

    private void StepWalkingLift(in FigureGoal goal, float walk, bool isAtOnce)
    {
        walkedPixels += MathF.Abs(goal.WalkSpeed) / stepsPerSecond;
        float step = MathF.Abs(MathF.Sin(walkedPixels / movement.Walking.StepLength * MathF.PI));

        // Everybody ends at the lower edge of the window, so they sink between two steps and never rise above it.
        walkingLift.MoveTo(goal.IsCalm ? 0f : (step - 1f) * movement.Walking.StepHeight * MathF.Abs(walk), isAtOnce);
    }

    private void StepHair(in FigureGoal goal, bool isAtOnce)
    {
        if (isAtOnce || goal.IsCalm)
        {
            swinging.Stop();
        }
        else
        {
            float turning = headTurn.Speed * movement.Swinging.PixelsPerTurn;
            swinging.Step(goal.WalkSpeed + turning + leaning.Speed + weight.Speed + HeadForward.Speed + HeadTilt.Speed);
        }

        Pictures.MoveTo(FigureValue.HairSwing, swinging.Value, isAtOnce);
    }
}
