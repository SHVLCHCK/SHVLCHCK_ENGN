// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.PaintedPlaces;

/// <summary>Finds which part of a painting fills a window. The painting is 1 high and lies around 0, 0.</summary>
/// <param name="aspect">How wide the painting is for a height of 1.</param>
/// <param name="focus">What is always in sight.</param>
/// <param name="motion">How the view moves.</param>
internal sealed class ViewAim(float aspect, ViewArea focus, ViewMotion motion)
{
    /// <summary>How far the edge of the view and of near things can be moved together.</summary>
    public static float FindRoom(ViewMotion motion)
    {
        return (motion.Way + motion.Follow) * (1f + motion.Depth);
    }

    /// <summary>Gives the height of the view. It is the largest at which the painting still fills the window.</summary>
    /// <param name="windowAspect">How wide the window is for a height of 1.</param>
    public float FindHeight(float windowAspect)
    {
        return MathF.Min(1f, aspect / windowAspect) / motion.Zoom;
    }

    /// <summary>Gives the middle of the view while nothing moves: as near to the middle of the painting as the focus allows.</summary>
    /// <param name="windowAspect">How wide the window is for a height of 1.</param>
    public Vector2 FindMiddle(float windowAspect)
    {
        float height = FindHeight(windowAspect);
        float room = FindRoom(motion);
        float x = FindMiddle((focus.Left - 0.5f) * aspect, (focus.Right - 0.5f) * aspect, height * windowAspect, aspect, room);
        float y = FindMiddle(0.5f - focus.Bottom, 0.5f - focus.Top, height, 1f, room);
        return new Vector2(x, y);
    }

    /// <summary>Gives how far the view goes by itself at a time. Aside and up take different times, so the way is never the same.</summary>
    public Vector2 FindWay(double seconds)
    {
        double turn = seconds / motion.Seconds * Math.Tau;
        return new Vector2((float)Math.Sin(turn), (float)Math.Sin((turn * 0.618) + 1.0) * 0.6f) * (motion.Way * 0.85f);
    }

    /// <summary>Gives a camera's view for a window.</summary>
    /// <param name="camera">The camera that is turned there.</param>
    /// <param name="screen">The window.</param>
    /// <param name="moved">How far the view has gone from its middle.</param>
    public void Turn(Camera camera, ScreenSize screen, Vector2 moved)
    {
        float windowAspect = screen.Width / (float)screen.Height;
        camera.ViewHeight = FindHeight(windowAspect);
        camera.Target = new Vector3(FindMiddle(windowAspect) + moved, 0f);
    }

    /// <param name="from">One side of the focus.</param>
    /// <param name="to">The other side.</param>
    /// <param name="length">How much is in sight.</param>
    /// <param name="all">How long the painting is.</param>
    /// <param name="room">How much has to be left at each end.</param>
    private static float FindMiddle(float from, float to, float length, float all, float room)
    {
        // Moving must not push the focus out of sight either.
        float free = (length / 2f) - room;
        float middle = to - from > free * 2f ? (from + to) / 2f : Math.Clamp(0f, to - free, from + free);
        float most = MathF.Max(((all - length) / 2f) - room, 0f);
        return Math.Clamp(middle, -most, most);
    }
}
