// 261229_code
// 261229_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>
/// What all materials of a picture need to know about the viewer and the surroundings, for MaterialNumbers.hlsli. The fields are in the same
/// order there.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MaterialViewUniforms
{
    /// <summary>Where the viewer is. In a flat view, it is the way to them.</summary>
    public Vector3 Viewer;
    public float IsFlat;
    public Vector3 SkyTop;
    public float HalvingsPerDegree;
    public Vector3 SkyHorizon;
    public float HasLight;
    public Vector3 SkyGround;

    /// <summary>1 when there is a picture of the surroundings, and 0 when things mirror only the sky.</summary>
    public float HasSurroundings;

    /// <summary>Where that picture was taken.</summary>
    public Vector3 Place;

    /// <summary>The number of its smallest and softest copy.</summary>
    public float SoftestCopy;
    public Vector3 RoomFrom;
    public float HasRoom;
    public Vector3 RoomTo;
    public float Unused1;
    public Vector3 Forward;
    public float Unused2;
    public Vector3 ToRightEdge;
    public float PictureWidth;
    public Vector3 ToTopEdge;
    public float PictureHeight;

    /// <param name="frame">The frame.</param>
    /// <param name="view">How it is seen.</param>
    /// <param name="size">The size of the picture.</param>
    /// <param name="surroundings">The picture of what is around, or null for only the sky.</param>
    public static MaterialViewUniforms From(Frame frame, in WorldView view, ScreenSize size, SurroundingsMemory? surroundings)
    {
        Color background = frame.BackgroundColor;
        SkyPose sky = frame.SkyPose ?? new SkyPose(background, background, background, HorizonDegrees: 1f);

        MaterialViewUniforms uniforms = new()
        {
            Viewer = view.Eye ?? -GetWay(view.Sky.Middle),
            IsFlat = view.Eye is null ? 1f : 0f,
            SkyTop = GetColor(sky.TopColor),
            HalvingsPerDegree = 1f / sky.HorizonDegrees,
            SkyHorizon = GetColor(sky.HorizonColor),
            HasLight = frame.LightPose is null ? 0f : 1f,
            SkyGround = GetColor(sky.GroundColor),
            Forward = GetWay(view.Sky.Middle),
            ToRightEdge = GetWay(view.Sky.ToRightEdge),
            PictureWidth = size.Width,
            ToTopEdge = GetWay(view.Sky.ToTopEdge),
            PictureHeight = size.Height,
        };

        if (surroundings is { IsReady: true })
        {
            uniforms.HasSurroundings = 1f;
            uniforms.Place = surroundings.Pose.Place;
            uniforms.SoftestCopy = surroundings.CopyCount - 1;

            if (surroundings.Pose is { RoomFrom: Vector3 from, RoomTo: Vector3 to })
            {
                uniforms.HasRoom = 1f;
                uniforms.RoomFrom = from;
                uniforms.RoomTo = to;
            }
        }

        return uniforms;
    }

    private static Vector3 GetColor(Color color)
    {
        return new Vector3(color.Red, color.Green, color.Blue);
    }

    private static Vector3 GetWay(Vector4 way)
    {
        return new Vector3(way.X, way.Y, way.Z);
    }
}
