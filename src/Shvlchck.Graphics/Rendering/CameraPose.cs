// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What a camera sees at one moment, with the math that drawing and picking share.</summary>
/// <remarks>
/// Depth runs backward, from 1 close to the camera to 0 far away. Floating-point numbers are most exact near 0, so this
/// spreads the exactness evenly over the distance.
/// </remarks>
internal readonly struct CameraPose
{
    /// <summary>The nearest visible distance, as a part of the distance to the target.</summary>
    private const float NearestPart = 0.01f;

    /// <summary>How many view heights a flat view reaches in front of the target and behind it.</summary>
    private const float FlatReach = 100f;

    /// <summary>Below this, a view is so close to edge-on that sprites have no useful distance.</summary>
    private const float SmallestSlope = 0.0001f;

    private readonly bool isFlat;
    private readonly Quaternion rotation;

    /// <summary>Where a perspective camera is. For a flat view, distances are measured from the target.</summary>
    private readonly Vector3 origin;

    /// <summary>The distance to the target of a perspective camera.</summary>
    private readonly float targetDistance;

    /// <param name="camera">The camera.</param>
    /// <param name="aspectRatio">How many times wider than high the picture is. It decides how much height is visible.</param>
    public CameraPose(Camera camera, float aspectRatio)
    {
        isFlat = camera.View == CameraView.Flat;
        ViewHeight = FindViewHeight(camera, aspectRatio);
        Target = camera.Target;
        rotation = camera.Rotation;
        Forward = Vector3.Transform(-Vector3.UnitZ, rotation);
        targetDistance = ViewHeight / 2f / MathF.Tan(camera.FieldOfView / 2f);
        origin = isFlat ? camera.Target : camera.Target - (Forward * targetDistance);
    }

    /// <param name="camera">The camera.</param>
    /// <param name="screen">The size of the picture. It also says whether a flat view is drawn as pixel art.</param>
    public CameraPose(Camera camera, ScreenSize screen)
        : this(camera, screen.AspectRatio)
    {
        Grid = PixelArtGrid.TryCreate(camera, screen, ViewHeight);

        if (Grid is PixelArtGrid grid)
        {
            ViewHeight = grid.ViewHeight;
            Target = grid.Target;
            origin = grid.Target;
        }
    }

    /// <summary>Copies a pose, and moves the view a little.</summary>
    private CameraPose(in CameraPose from, Vector2 offset)
    {
        this = from;

        if (from.Grid is PixelArtGrid grid)
        {
            Grid = grid.Move(offset);
            Target = Grid.Value.Target;
            origin = Target;
            return;
        }

        Vector3 way = (Right * offset.X) + (Up * offset.Y);
        Target += way;
        origin += way;
    }

    /// <summary>Copies a pose, and shows less of the world.</summary>
    private CameraPose(in CameraPose from, float zoom, Vector3 toward)
    {
        this = from;
        ViewHeight = from.ViewHeight / zoom;

        // What is at that place stays there on the picture, and everything else moves away from it.
        Vector3 way = (toward - from.Target) * (1f - (1f / zoom));
        Vector3 aside = way - (Forward * Vector3.Dot(way, Forward));
        Target += aside;
        origin += aside;
    }

    /// <summary>What puts the view and its sprites on whole pixels, or null when the view is not drawn as pixel art.</summary>
    public PixelArtGrid? Grid { get; }

    /// <summary>The point in the middle of the picture.</summary>
    public Vector3 Target { get; }

    /// <summary>How much of the world fits between the bottom and the top of the picture at the target.</summary>
    public float ViewHeight { get; }

    /// <summary>Where the viewer is, or null for a flat view, which has no distances.</summary>
    public Vector3? Eye => isFlat ? null : origin;

    /// <summary>The nearest visible distance of a perspective view, or 0 for a flat one. Its depth is this number divided by the distance.</summary>
    public float NearestDistance => isFlat ? 0f : targetDistance * NearestPart;

    /// <summary>How far a flat view reaches in front of the target and behind it, in units of the world.</summary>
    public float FlatReachInUnits => FlatReach * ViewHeight;

    /// <summary>The way that the camera looks, with a length of 1.</summary>
    public Vector3 Forward { get; }

    /// <summary>The direction in the world that points right on the picture.</summary>
    public Vector3 Right => Vector3.Transform(Vector3.UnitX, rotation);

    /// <summary>The direction in the world that points up on the picture.</summary>
    public Vector3 Up => Vector3.Transform(Vector3.UnitY, rotation);

    /// <summary>Gives the same view from a place a little to the side. Pixel art moves by whole pixels of the picture.</summary>
    /// <param name="offset">How far to the right and up on the picture, in units of the world at the target.</param>
    public CameraPose Move(Vector2 offset)
    {
        return new CameraPose(this, offset);
    }

    /// <summary>Gives a view that shows everything larger. Pixel art stays as it is, because its pixels could only get twice as large at once.</summary>
    /// <param name="zoom">How much larger it is. 1 changes nothing.</param>
    /// <param name="toward">The place that stays where it is on the picture. In a perspective view, this is exact as far away as the target.</param>
    public CameraPose Zoom(float zoom, Vector3 toward)
    {
        return Grid is null ? new CameraPose(this, zoom, toward) : this;
    }

    /// <summary>Gives the matrix that places the world on the picture, for multiplying with a row vector on the left.</summary>
    /// <param name="aspectRatio">
    /// The shape of the picture. While the player resizes the window, it can differ a little from the one that the pose was made
    /// for.
    /// </param>
    public Matrix4x4 GetWorldToClip(float aspectRatio)
    {
        Matrix4x4 worldToCamera =
            Matrix4x4.CreateTranslation(-origin) * Matrix4x4.CreateFromQuaternion(Quaternion.Conjugate(rotation));

        return worldToCamera * (isFlat ? GetFlatProjection(aspectRatio) : GetPerspectiveProjection(aspectRatio));
    }

    /// <summary>
    /// Gives what has to be added to <see cref="Forward"/> for the way to the middle of the right edge of the picture, and to the
    /// middle of its top edge. A flat view looks the same way everywhere.
    /// </summary>
    public (Vector3 ToRight, Vector3 ToTop) GetWaysToEdges(float aspectRatio)
    {
        if (isFlat)
        {
            return (Vector3.Zero, Vector3.Zero);
        }

        float toTop = ViewHeight / 2f / targetDistance;
        return (Right * (toTop * aspectRatio), Up * toTop);
    }

    /// <summary>Gives how far away a point is, measured straight along the view.</summary>
    public float GetDistance(Vector3 position)
    {
        return MakeSortable(Vector3.Dot(position - origin, Forward));
    }

    /// <summary>Gives how much of the world fits between the bottom and the top of the picture as far away as a point is.</summary>
    public float GetViewHeightAt(Vector3 position)
    {
        return isFlat ? ViewHeight : ViewHeight * MathF.Max(GetDistance(position), NearestDistance) / targetDistance;
    }

    /// <summary>Gives how long something short and upright looks on the picture, compared with something level that is as long and as far away.</summary>
    /// <param name="position">Where it is.</param>
    public float GetUprightShare(Vector3 position)
    {
        if (isFlat)
        {
            return Up.Y;
        }

        // Its upper end is higher on the picture, and also a little nearer. What is nearer is farther from the middle of the picture.
        Vector3 way = position - origin;
        float distance = MathF.Max(Vector3.Dot(way, Forward), NearestDistance);
        return Up.Y - (Vector3.Dot(way, Up) / distance * Forward.Y);
    }

    /// <summary>Gives where a point is on the picture, or null when it is not in front of the viewer.</summary>
    /// <param name="position">The point.</param>
    /// <param name="screen">The size of the picture.</param>
    /// <returns>The place in pixels from the top left corner.</returns>
    public Vector2? FindOnPicture(Vector3 position, ScreenSize screen)
    {
        Vector4 clip = Vector4.Transform(new Vector4(position, 1f), GetWorldToClip(screen.AspectRatio));

        return clip.W > NearestDistance
            ? new Vector2((clip.X / clip.W) + 1f, 1f - (clip.Y / clip.W)) / 2f * new Vector2(screen.Width, screen.Height)
            : null;
    }

    /// <summary>Gives how far along the middle of the view a sprite's plane is.</summary>
    /// <remarks>
    /// Sprites that face the same way are parallel, so this order is right for whole sprites even when the camera is tilted.
    /// Sprites that face the front and have the same Z get exactly the same distance.
    /// </remarks>
    public float GetSpriteDistance(Vector3 center, SpriteFacing facing)
    {
        return facing switch
        {
            SpriteFacing.Camera => GetDistance(center),
            SpriteFacing.Upright => GetUprightDistance(center),
            _ => GetFrontDistance(center),
        };
    }

    /// <summary>Follows the view from a place on the picture to the point with the given Z.</summary>
    /// <param name="fromCenter">The place on the picture, from -1 to 1 with Y pointing up.</param>
    /// <param name="aspectRatio">How many times wider than high the picture is.</param>
    /// <param name="z">The Z of the point to find.</param>
    /// <returns>The point, or null when the view never gets there.</returns>
    public Vector3? FindPointAtZ(Vector2 fromCenter, float aspectRatio, float z)
    {
        (Vector3 start, Vector3 direction) = GetLineOfSight(fromCenter, aspectRatio);
        return FindSteps(direction, direction.Z, z - start.Z) is float steps
            ? (start + (direction * steps)) with { Z = z }
            : null;
    }

    /// <summary>Follows the view from a place on the picture to the point with the given Y.</summary>
    /// <param name="fromCenter">The place on the picture, from -1 to 1 with Y pointing up.</param>
    /// <param name="aspectRatio">How many times wider than high the picture is.</param>
    /// <param name="y">The Y of the point to find.</param>
    /// <returns>The point, or null when the view never gets there.</returns>
    public Vector3? FindPointAtY(Vector2 fromCenter, float aspectRatio, float y)
    {
        (Vector3 start, Vector3 direction) = GetLineOfSight(fromCenter, aspectRatio);
        return FindSteps(direction, direction.Y, y - start.Y) is float steps
            ? (start + (direction * steps)) with { Y = y }
            : null;
    }

    /// <summary>A narrow picture needs more height, so that the smallest width still fits.</summary>
    private static float FindViewHeight(Camera camera, float aspectRatio)
    {
        return camera.MinimumViewWidth is float width
            ? MathF.Max(camera.ViewHeight, width / aspectRatio)
            : camera.ViewHeight;
    }

    /// <summary>Gives the line of everything that is behind each other at one place on the picture.</summary>
    private (Vector3 Start, Vector3 Direction) GetLineOfSight(Vector2 fromCenter, float aspectRatio)
    {
        Vector3 offset = Vector3.Transform(
            new Vector3(fromCenter.X * aspectRatio, fromCenter.Y, 0f) * ViewHeight / 2f, rotation);

        return isFlat ? (origin + offset, Forward) : (origin, (Forward * targetDistance) + offset);
    }

    /// <summary>Finds how many times a direction leads to a plane, or null when it never gets there.</summary>
    /// <param name="direction">The direction.</param>
    /// <param name="slope">The part of the direction that leads straight to the plane.</param>
    /// <param name="distance">How far it is straight to the plane.</param>
    private float? FindSteps(Vector3 direction, float slope, float distance)
    {
        if (MathF.Abs(slope) < SmallestSlope * direction.Length())
        {
            return null;
        }

        float steps = distance / slope;

        // A perspective view sees nothing that is behind it.
        return isFlat || steps > 0f ? steps : null;
    }

    /// <summary>A sprite that faces the front fills a plane with one Z.</summary>
    private float GetFrontDistance(Vector3 center)
    {
        if (MathF.Abs(Forward.Z) < SmallestSlope)
        {
            return GetDistance(center);
        }

        return MakeSortable((center.Z - origin.Z) / Forward.Z);
    }

    /// <summary>An upright sprite fills a vertical plane, which is straight across the horizontal part of the view.</summary>
    private float GetUprightDistance(Vector3 center)
    {
        Vector2 horizontalForward = new(Forward.X, Forward.Z);
        float slope = horizontalForward.LengthSquared();

        if (slope < SmallestSlope)
        {
            return GetDistance(center);
        }

        Vector3 offset = center - origin;
        return MakeSortable(Vector2.Dot(new Vector2(offset.X, offset.Z), horizontalForward) / slope);
    }

    /// <summary>A flat view shows both sides of its target. A perspective view has two sides that never overlap.</summary>
    private float MakeSortable(float distance)
    {
        // Adding 0 turns -0 into 0, because the two would sort differently.
        return (isFlat ? distance : MathF.Abs(distance)) + 0f;
    }

    private Matrix4x4 GetFlatProjection(float aspectRatio)
    {
        float reach = FlatReachInUnits;

        return new Matrix4x4(
            2f / (ViewHeight * aspectRatio), 0f, 0f, 0f,
            0f, 2f / ViewHeight, 0f, 0f,
            0f, 0f, 0.5f / reach, 0f,
            0f, 0f, 0.5f, 1f);
    }

    private Matrix4x4 GetPerspectiveProjection(float aspectRatio)
    {
        float scale = targetDistance / (ViewHeight / 2f);

        // The depth is nearest / distance, so it reaches 0 only infinitely far away.
        return new Matrix4x4(
            scale / aspectRatio, 0f, 0f, 0f,
            0f, scale, 0f, 0f,
            0f, 0f, 0f, -1f,
            0f, 0f, NearestDistance, 0f);
    }
}
