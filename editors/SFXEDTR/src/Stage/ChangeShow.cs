// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>Plays a change from one picture to the next, there and back, with a short rest before and after it.</summary>
internal sealed class ChangeShow(GraphicsDevice graphics)
{
    private const float SecondsBefore = 0.7f;
    private const float SecondsAfter = 0.9f;

    private readonly PictureChanger changer = new(graphics);
    private EffectChange? change;
    private ScreenSize startedSize;
    private bool hasStarted;
    private float seconds;

    /// <summary>Whether this round goes back to where the last one came from.</summary>
    public bool GoesBack { get; private set; }

    /// <summary>Whether the change is over and the new picture was seen for a moment.</summary>
    public bool IsOver => seconds >= SecondsBefore + Length + SecondsAfter;

    /// <summary>Whether only the old picture is seen, as it lives.</summary>
    public bool IsBefore => seconds <= SecondsBefore;

    /// <summary>Gets or sets how far the change has come, from 0 for only the old picture to 1 for only the new one.</summary>
    public float Share
    {
        get => Math.Clamp((seconds - SecondsBefore) / Length, 0f, 1f);
        set => seconds = SecondsBefore + (Math.Clamp(value, 0f, 1f) * Length);
    }

    private float Length => change?.Seconds ?? 1f;

    public void SetUp(EffectChange shown)
    {
        change = shown;
        hasStarted = false;
    }

    /// <summary>Begins a round.</summary>
    public void Restart(bool goesBack = false)
    {
        GoesBack = goesBack;
        hasStarted = false;
        seconds = 0f;
    }

    /// <summary>Goes on.</summary>
    /// <returns>Whether the change begins in this step.</returns>
    public bool Step(float stepSeconds)
    {
        bool wasBefore = IsBefore;
        seconds += stepSeconds;
        return wasBefore && !IsBefore;
    }

    /// <summary>Keeps the old picture as soon as the change has begun, as a game does. Call it before the picture is drawn.</summary>
    /// <param name="size">The size of the picture.</param>
    /// <param name="chance">The number for chance.</param>
    /// <param name="drawBefore">What draws the old picture.</param>
    public void Prepare(ScreenSize size, int chance, Action<Frame> drawBefore)
    {
        if (IsBefore || (hasStarted && startedSize == size))
        {
            return;
        }

        const float Numbers = 0.618f;
        change!.Start(changer, size, drawBefore, chance: chance * Numbers % 1f);
        startedSize = size;
        hasStarted = true;
    }

    /// <summary>Puts the change onto the new picture.</summary>
    public void Use(Frame frame)
    {
        if (!IsBefore)
        {
            changer.GoTo(Share);
            changer.Use(frame);
        }
    }
}
