// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Graphics;

/// <summary>Changes from what is on the screen now to something else, for example from a menu to the game.</summary>
/// <remarks>
/// Before the game changes to its next scene, call <see cref="Start"/> with what draws the present one. It is kept as a picture. From then on,
/// call <see cref="Step"/> in every step and <see cref="Use"/> at the end of every picture. The new scene goes on below the change, and at the
/// end it is seen exactly as it is.<br/>
/// Everything on the picture changes, also texts and menus. A new change can start while another one runs. It then begins with what was seen.
/// </remarks>
public sealed class PictureChanger : IDisposable
{
    private readonly GraphicsDevice device;
    private DrawnPicture? before;
    private DrawnPicture? spare;
    private float length = 1f;
    private float time = 1f;

    /// <summary>Creates something that changes pictures. Keep it as long as the game runs.</summary>
    /// <param name="device">The connection to the graphics card.</param>
    public PictureChanger(GraphicsDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);
        this.device = device;
    }

    /// <summary>Gets what the change looks like.</summary>
    public ChangeLook Look { get; private set; }

    /// <summary>Gets how far the change has come, from 0 for only the old picture to 1 for only the new one.</summary>
    public float Share => time >= length ? 1f : time / length;

    /// <summary>Gets whether only the new picture is seen.</summary>
    public bool IsOver => time >= length;

    /// <summary>Starts a change. Call it before the game changes anything.</summary>
    /// <param name="look">What it looks like.</param>
    /// <param name="seconds">How long it takes, above 0.</param>
    /// <param name="size">How large the window is, such as the last <see cref="Frame.ScreenSize"/>.</param>
    /// <param name="drawWhatIsSeenNow">
    /// Draws the picture that is on the screen now, such as <c>Game.Draw</c>. When it calls <see cref="Use"/> itself, a change that still runs is
    /// also on it.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the graphics card fails.
    /// </exception>
    public void Start(in ChangeLook look, float seconds, ScreenSize size, Action<Frame> drawWhatIsSeenNow)
    {
        ArgumentNullException.ThrowIfNull(drawWhatIsSeenNow);
        look.ThrowIfImpossible();
        NumberCheck.ThrowIfNotAboveZero(seconds, nameof(seconds));

        // The picture of a change that still runs is needed to draw the next one.
        DrawnPicture next = GetSpare(size);
        next.Draw(drawWhatIsSeenNow);
        (before, spare) = (next, before);
        Look = look;
        length = seconds;
        time = 0f;
    }

    /// <summary>Lets time go by. Without it, the change stands still.</summary>
    /// <param name="stepSeconds">How much time went by.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the time is below 0.
    /// </exception>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));
        time = MathF.Min(time + stepSeconds, length);
    }

    /// <summary>Goes to a moment of the change, such as 0.5 for the middle.</summary>
    /// <param name="share">How far it has come, from 0 to 1.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when it is not a number from 0 to 1.
    /// </exception>
    public void GoTo(float share)
    {
        NumberCheck.ThrowIfNotPart(share, nameof(share));
        time = share * length;
    }

    /// <summary>Ends the change at once. Only the new picture is seen.</summary>
    public void Stop()
    {
        time = length;
    }

    /// <summary>Shows the change on a picture. Call it for every picture. When the change is over, it does nothing.</summary>
    /// <param name="frame">The picture, with the new scene.</param>
    public void Use(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        if (!IsOver && before is not null)
        {
            frame.UseChange(before.Texture, Look, Share);
        }
    }

    /// <summary>Frees the memory that the old pictures take.</summary>
    public void Dispose()
    {
        before?.Dispose();
        spare?.Dispose();
        before = null;
        spare = null;
        Stop();
    }

    private DrawnPicture GetSpare(ScreenSize size)
    {
        if (spare is null || spare.Texture.Width != size.Width || spare.Texture.Height != size.Height)
        {
            spare?.Dispose();
            spare = new DrawnPicture(device, size.Width, size.Height);
        }

        return spare;
    }
}
