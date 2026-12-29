// 261228_code
// 261228_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One shape in one color, for Silhouette.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct SilhouetteUniforms
{
    public Matrix4x4 MeshToWorld;

    /// <summary>Red, green, blue and alpha.</summary>
    public Vector4 Color;

    /// <summary>How wide the edge is, in units of the world, or 0 for the inside.</summary>
    public float Width;

    /// <summary>How far it moves toward the viewer before its depth is compared.</summary>
    public float Closer;
    public float NearestDistance;
    public float DepthPerUnit;
    public Vector4 TextureArea;
    public Vector3 Center;
    public float Rotation;
    public Vector2 Size;
    public float Facing;

    /// <summary>The graphics card wants each group of four numbers to be complete.</summary>
    public float Unused;

    /// <param name="silhouette">The shape.</param>
    /// <param name="camera">The camera.</param>
    public static SilhouetteUniforms From(in SilhouetteInstance silhouette, in CameraPose camera)
    {
        // Two things at the same place do not always get exactly the same depth, so what covers the thing itself lies a little in front, and the
        // edge a little behind it.
        const float CoverPart = 0.001f;
        float viewHeight = camera.GetViewHeightAt(silhouette.Position);
        float closer = silhouette.Look.Part switch
        {
            SilhouettePart.Inside => viewHeight * CoverPart,
            SilhouettePart.Edge => -viewHeight * CoverPart,
            _ => silhouette.Look.HiddenFrom,
        };

        Color color = silhouette.Look.Color;
        SilhouetteUniforms uniforms = new()
        {
            Color = new Vector4(color.Red, color.Green, color.Blue, color.Alpha),
            Width = silhouette.IsEdge ? silhouette.Look.Width : 0f,
            Closer = closer,
            NearestDistance = camera.NearestDistance,
            DepthPerUnit = 0.5f / camera.FlatReachInUnits,
        };

        if (silhouette.IsMesh)
        {
            uniforms.MeshToWorld = MeshUniforms.From(silhouette.Mesh).MeshToWorld;
            return uniforms;
        }

        SpriteInstance sprite = camera.Grid is PixelArtGrid grid ? grid.Place(silhouette.Sprite, silhouette.Texture) : silhouette.Sprite;
        uniforms.TextureArea = sprite.TextureArea;
        uniforms.Center = sprite.Center;
        uniforms.Rotation = sprite.Rotation;
        uniforms.Size = sprite.Size;
        uniforms.Facing = (float)sprite.Facing;
        return uniforms;
    }
}
