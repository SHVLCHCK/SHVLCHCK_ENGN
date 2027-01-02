// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.CardViews;

/// <summary>
/// Finds cards below the mouse. The cards always lie on the same table. Either a camera looks at it in 3D, or the game draws it flat with
/// <see cref="FlatCard"/>.
/// </summary>
public sealed class CardCamera
{
    private readonly Camera camera;
    private readonly bool isFlat;

    private CardCamera(Camera camera, bool isFlat)
    {
        ArgumentNullException.ThrowIfNull(camera);
        this.camera = camera;
        this.isFlat = isFlat;
    }

    /// <summary>For a game that draws cards as flat pictures. The camera is one for 2D games, without a turn.</summary>
    /// <param name="camera">The camera that the game draws with.</param>
    public static CardCamera CreateFlat(Camera camera)
    {
        return new CardCamera(camera, isFlat: true);
    }

    /// <summary>For a game that draws cards as things in 3D.</summary>
    /// <param name="camera">The camera that the game draws with. It can look at the table from any side.</param>
    public static CardCamera CreateInSpace(Camera camera)
    {
        return new CardCamera(camera, isFlat: false);
    }

    /// <summary>Finds where a place of the table is in the picture.</summary>
    /// <param name="place">The place, with Y up from the table and Z toward the player.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <returns>The place in pixels, or null when it is behind the camera.</returns>
    public Vector2? FindOnScreen(Vector3 place, ScreenSize screen)
    {
        return camera.WorldToScreen(isFlat ? new Vector3(place.X, -place.Z, 0f) : place, screen);
    }

    /// <summary>Finds the place of the table that is below the mouse.</summary>
    /// <param name="mouse">Where the mouse is on the picture, in pixels.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <param name="height">How high above the table to look, such as where a card is carried.</param>
    /// <returns>The place, or null when the mouse is above the horizon.</returns>
    public Vector3? FindOnTable(Vector2 mouse, ScreenSize screen, float height = 0f)
    {
        if (!isFlat)
        {
            return camera.ScreenToGround(mouse, screen, height);
        }

        return camera.ScreenToWorld(mouse, screen) is Vector3 place ? new Vector3(place.X, height, -place.Y) : null;
    }

    /// <summary>Says whether the mouse is on something flat, such as a card.</summary>
    internal bool IsOn(Vector2 mouse, ScreenSize screen, in Pose pose, Vector2 halfSize)
    {
        ReadOnlySpan<Vector3> corners =
            [new(-halfSize.X, 0f, -halfSize.Y), new(halfSize.X, 0f, -halfSize.Y), new(halfSize.X, 0f, halfSize.Y), new(-halfSize.X, 0f, halfSize.Y)];
        Span<Vector2> places = stackalloc Vector2[corners.Length];

        for (int index = 0; index < corners.Length; index++)
        {
            if (FindOnScreen(pose.FindPlace(corners[index]), screen) is not Vector2 place)
            {
                return false;
            }

            places[index] = place;
        }

        // The corners go around clockwise in the picture, so a point inside is to the right of every side.
        for (int index = 0; index < places.Length; index++)
        {
            Vector2 side = places[(index + 1) % places.Length] - places[index];
            Vector2 way = mouse - places[index];

            if ((side.X * way.Y) - (side.Y * way.X) < 0f)
            {
                return false;
            }
        }

        return true;
    }
}
