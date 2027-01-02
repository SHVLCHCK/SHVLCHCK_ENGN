// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>Decides which part of the world a frame shows. Use it with <see cref="Frame.UseCamera"/>.</summary>
/// <remarks>
/// The camera looks at <see cref="Target"/>, along the negative Z direction unless it is turned. Switching the view keeps
/// everything at the target the same size.
/// </remarks>
public sealed class Camera
{
    private const float MostUprightStretch = 4f;

    /// <summary>Gets or sets whether far things look smaller. A new camera is flat.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is not one of the views.
    /// </exception>
    public CameraView View
    {
        get;
        set
        {
            if (value is not (CameraView.Flat or CameraView.Perspective))
            {
                throw new ArgumentOutOfRangeException(nameof(View), value, "The view must be Flat or Perspective.");
            }

            field = value;
        }
    }

    /// <summary>Gets or sets the point in the middle of the picture.</summary>
    /// <exception cref="ArgumentException">
    /// Thrown when a part of the position is not an ordinary number.
    /// </exception>
    public Vector3 Target
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotFinite(value, nameof(Target));
            field = value;
        }
    }

    /// <summary>Gets or sets how much of the world fits between the bottom and the top of the picture at the target.</summary>
    /// <remarks>
    /// The width follows from the shape of the window. Set <see cref="MinimumViewWidth"/> too when a certain width must always
    /// be visible. A flat view shows things up to 100 times this far in front of the target and behind it. A perspective view has
    /// no limit in the distance.<br/>
    /// In a game that is drawn as pixel art, a flat view shows as much as fits with a whole enlargement. That is at least nine
    /// tenths of this height, and often more. <see cref="GetViewSize"/> gives the real size.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the height is not an ordinary number above 0.
    /// </exception>
    public float ViewHeight
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(ViewHeight));
            field = value;
        }
    } = 10f;

    /// <summary>Gets or sets the width of the world at the target that is always visible, or null for no such width.</summary>
    /// <remarks>
    /// In a window that is too narrow for it, the camera shows more height than <see cref="ViewHeight"/>. Set both to the size
    /// of a field, and the whole field is visible in a window of any shape.
    /// With pixel art, leave a margin around the field, because up to a tenth of the width can be cut off.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the width is not an ordinary number above 0.
    /// </exception>
    public float? MinimumViewWidth
    {
        get;
        set
        {
            if (value is float width)
            {
                NumberCheck.ThrowIfNotAboveZero(width, nameof(MinimumViewWidth));
            }

            field = value;
        }
    }

    /// <summary>Gets or sets how the camera is turned around its target.</summary>
    /// <exception cref="ArgumentException">
    /// Thrown when the value is not a rotation, such as when all its parts are 0.
    /// </exception>
    public Quaternion Rotation
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotRotation(value, nameof(Rotation));
            field = Quaternion.Normalize(value);
        }
    } = Quaternion.Identity;

    /// <summary>Gets or sets the angle between the bottom and the top of a perspective view, in radians.</summary>
    /// <remarks>A larger angle makes depth look stronger. The camera moves closer to the target to make up for it.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the angle is not above 0 and below pi.
    /// </exception>
    public float FieldOfView
    {
        get;
        set
        {
            if (!(value > 0f && value < MathF.PI))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(FieldOfView), value, "The angle must be above 0 and below pi. It is in radians, not degrees.");
            }

            field = value;
        }
    } = MathF.PI / 4f;

    /// <summary>
    /// Puts a camera with a perspective view somewhere, and lets it look at a point. It sets <see cref="Target"/>,
    /// <see cref="ViewHeight"/> and <see cref="Rotation"/> for that.
    /// </summary>
    /// <remarks>
    /// Set <see cref="FieldOfView"/> before it. Leave <see cref="MinimumViewWidth"/> at null, because it moves the camera back in a
    /// narrow window. A flat view is not anywhere, so it only looks in the same direction.
    /// </remarks>
    /// <param name="position">Where the camera is.</param>
    /// <param name="target">The point in the middle of the picture.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when both are the same place or less than a millionth of a unit apart, or when a part of one is not an ordinary number.
    /// </exception>
    public void LookFrom(Vector3 position, Vector3 target)
    {
        NumberCheck.ThrowIfNotFinite(position, nameof(position));
        NumberCheck.ThrowIfNotFinite(target, nameof(target));
        Vector3 way = target - position;
        float distance = way.Length();

        if (distance < 0.000001f)
        {
            throw new ArgumentException($"The camera cannot be at its target {target}. Put one of them somewhere else.", nameof(target));
        }

        Vector3 direction = way / distance;

        // Straight down, no side is ahead. Then the far side is at the top of the picture.
        float around = direction is { X: 0f, Z: 0f } ? 0f : MathF.Atan2(-direction.X, -direction.Z);

        // A camera is placed by its target and by how much it shows there. This height puts it at the position.
        ViewHeight = 2f * distance * MathF.Tan(FieldOfView / 2f);
        Target = target;
        Rotation = Quaternion.CreateFromYawPitchRoll(around, MathF.Asin(Math.Clamp(direction.Y, -1f, 1f)), 0f);
    }

    /// <summary>Finds where a point of the world is on the screen.</summary>
    /// <param name="position">The point in the world.</param>
    /// <param name="screen">The size of the picture, such as <see cref="Frame.ScreenSize"/>.</param>
    /// <returns>
    /// The distance in pixels from the top left corner of the picture, or null when the point is behind the camera. The
    /// result can be outside the picture.
    /// </returns>
    public Vector2? WorldToScreen(Vector3 position, ScreenSize screen)
    {
        ThrowIfEmpty(screen);
        Vector4 clip = Vector4.Transform(position, new CameraPose(this, screen).GetWorldToClip(screen.AspectRatio));

        if (clip.W <= 0f)
        {
            return null;
        }

        return new Vector2(
            ((clip.X / clip.W) + 1f) / 2f * screen.Width,
            (1f - (clip.Y / clip.W)) / 2f * screen.Height);
    }

    /// <summary>Finds which point of the world is at a place on the screen, such as under the mouse.</summary>
    /// <remarks>Many points are behind each other on the screen, so the result is the one with the given Z.</remarks>
    /// <param name="position">The distance in pixels from the top left corner of the picture.</param>
    /// <param name="screen">The size of the picture, such as <see cref="Frame.ScreenSize"/>.</param>
    /// <param name="z">The Z of the point to find. A sprite has the same Z everywhere.</param>
    /// <returns>The point, or null when nothing with that Z is at that place on the screen.</returns>
    public Vector3? ScreenToWorld(Vector2 position, ScreenSize screen, float z = 0f)
    {
        ThrowIfEmpty(screen);
        return new CameraPose(this, screen).FindPointAtZ(GetPlaceFromCenter(position, screen), screen.AspectRatio, z);
    }

    /// <summary>
    /// Finds which point of level ground is at a place on the screen, such as the place on a table or a floor below the mouse.
    /// </summary>
    /// <remarks>
    /// It is for a camera that looks down on the ground. <see cref="ScreenToWorld"/> is for a flat game, in which everything has
    /// one Z. Something that is carried above a table stays below the mouse when <paramref name="height"/> is its own height.
    /// </remarks>
    /// <param name="position">The distance in pixels from the top left corner of the picture.</param>
    /// <param name="screen">The size of the picture, such as <see cref="Frame.ScreenSize"/>.</param>
    /// <param name="height">The Y of the ground.</param>
    /// <returns>The point, or null when the ground is not at that place on the screen, such as above the horizon.</returns>
    public Vector3? ScreenToGround(Vector2 position, ScreenSize screen, float height = 0f)
    {
        ThrowIfEmpty(screen);
        return new CameraPose(this, screen).FindPointAtY(GetPlaceFromCenter(position, screen), screen.AspectRatio, height);
    }

    /// <summary>Finds how much of the world fits on the picture at the target, for example to draw only what is visible.</summary>
    /// <remarks>
    /// It depends on the shape of the window. For pixel art it also depends on the size, because only whole enlargements are
    /// possible.
    /// </remarks>
    /// <param name="screen">The size of the picture, such as <see cref="Frame.ScreenSize"/>.</param>
    /// <returns>The width and height in units of the world, measured along the picture when the camera is turned.</returns>
    public Vector2 GetViewSize(ScreenSize screen)
    {
        ThrowIfEmpty(screen);
        float height = new CameraPose(this, screen).ViewHeight;
        return new Vector2(height * screen.AspectRatio, height);
    }

    /// <summary>Finds how far away a point of the world is, straight along the view and not along a slanted line.</summary>
    /// <remarks>It is the distance that a <see cref="BackgroundBlur"/> needs, such as that of the player.</remarks>
    /// <param name="position">The point in the world.</param>
    /// <param name="screen">The size of the picture, such as <see cref="Frame.ScreenSize"/>.</param>
    /// <returns>
    /// The distance in units of the world. It is below 0 behind a perspective camera. A flat one measures from its target.
    /// </returns>
    public float GetDistance(Vector3 position, ScreenSize screen)
    {
        ThrowIfEmpty(screen);
        CameraPose pose = new(this, screen);
        return Vector3.Dot(position - (pose.Eye ?? pose.Target), pose.Forward);
    }

    /// <summary>
    /// Finds how much taller an <see cref="SpriteFacing.Upright"/> sprite must be to have its right shape on the picture. Seen from above at a
    /// slant, everything upright looks shorter, but a drawn person should not.
    /// </summary>
    /// <remarks>
    /// Multiply the height of the sprite by it, and lift the sprite by half of the new height. It is a little different everywhere on the picture
    /// of a perspective view, so ask for the place where the sprite stands. The shadow gets longer by the same share.<br/>
    /// <code>
    /// float height = 1.5f * camera.GetUprightStretch(feet, frame.ScreenSize);
    /// frame.Draw(new Sprite(person)
    /// {
    ///     Position = feet + new Vector3(0f, height / 2f, 0f),
    ///     Size = new Vector2(1f, height),
    ///     Facing = SpriteFacing.Upright,
    /// });
    /// </code>
    /// </remarks>
    /// <param name="position">The point in the world where the sprite stands.</param>
    /// <param name="screen">The size of the picture, such as <see cref="Frame.ScreenSize"/>.</param>
    /// <returns>
    /// 1 for a camera that looks straight ahead, about 1.4 for one that looks down by 45 degrees, and never more than 4, because nothing can make
    /// up for a view from straight above.
    /// </returns>
    /// <exception cref="ArgumentException">Thrown when the screen has no size, or a part of the position is not an ordinary number.</exception>
    public float GetUprightStretch(Vector3 position, ScreenSize screen)
    {
        ThrowIfEmpty(screen);
        NumberCheck.ThrowIfNotFinite(position, nameof(position));
        return 1f / Math.Clamp(new CameraPose(this, screen).GetUprightShare(position), 1f / MostUprightStretch, 1f);
    }

    /// <summary>Makes a camera that stands still and shows a whole map, such as a board. One tile is one unit of the world.</summary>
    /// <param name="columns">How many tiles the map is wide.</param>
    /// <param name="rows">How many tiles it is high.</param>
    /// <param name="tilesAround">How much room there is below the map and above it, in tiles.</param>
    /// <returns>The camera.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the map has no size.</exception>
    public static Camera CreateForMap(float columns, float rows, float tilesAround)
    {
        NumberCheck.ThrowIfNotAboveZero(columns, nameof(columns));
        NumberCheck.ThrowIfNotAboveZero(rows, nameof(rows));
        return new Camera
        {
            Target = new Vector3(columns / 2f, rows / 2f, 0f),
            ViewHeight = rows + (2f * tilesAround),
            MinimumViewWidth = columns + 1f,
        };
    }

    /// <summary>Gives a place on the picture from -1 to 1, with Y pointing up.</summary>
    private static Vector2 GetPlaceFromCenter(Vector2 position, ScreenSize screen)
    {
        return new Vector2(
            (position.X / screen.Width * 2f) - 1f,
            1f - (position.Y / screen.Height * 2f));
    }

    private static void ThrowIfEmpty(ScreenSize screen)
    {
        if (screen.Width < 1 || screen.Height < 1)
        {
            throw new ArgumentException(
                $"The screen is {screen.Width} by {screen.Height} pixels, but both numbers must be at least 1.",
                nameof(screen));
        }
    }
}
