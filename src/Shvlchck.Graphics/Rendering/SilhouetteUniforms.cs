// 261230_code
// 261230_documentation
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

    /// <summary>How much higher a part of a figure becomes after it was turned, as a part of its height.</summary>
    public float ExtraHeight;

    /// <summary>How far it is from the sprite to where its figure stands, along the X and Z of the world.</summary>
    public Vector2 ToFigure;

    /// <summary>How far a part of a figure is turned after that, in radians, when it flies away as a piece.</summary>
    public float LastTurn;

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

        uniforms.Place(silhouette.Sprite, silhouette.Texture, camera);
        return uniforms;
    }

    /// <summary>Gives the same for a sprite in a guise.</summary>
    public static SilhouetteUniforms From(in GuiseInstance guise, in CameraPose camera)
    {
        // The rows of a broken signal slip out of the picture at most this far, as a part of the reach of the figure.
        const float RoomForSlips = 0.55f;
        const float LargestByte = 255f;
        PackedColor tint = guise.Sprite.Tint;
        bool isBroken = guise.Piece is null && guise.Look.Form == GuiseForm.BrokenSignal;

        SilhouetteUniforms uniforms = new()
        {
            Color = new Vector4(tint.Red, tint.Green, tint.Blue, tint.Alpha) / LargestByte,
            Width = isBroken ? guise.Look.Reach * guise.Look.Strength * RoomForSlips : 0f,
        };

        uniforms.Place(guise.Sprite, guise.Texture, camera);
        uniforms.LastTurn = guise.Piece is BrokenPiece piece && guise.Sprite.Part.IsPart ? piece.Rotation : 0f;
        return uniforms;
    }

    private void Place(in SpriteInstance sprite, Texture texture, in CameraPose camera)
    {
        SpriteInstance placed = camera.Grid is PixelArtGrid grid ? grid.Place(sprite, texture) : sprite;
        TextureArea = placed.TextureArea;
        Center = placed.Center;
        Rotation = placed.Rotation;
        Size = placed.Size;
        Facing = (float)placed.Facing;
        ExtraHeight = (float)placed.Part.ExtraHeight;
        ToFigure = new Vector2((float)placed.Part.ToFigureX, (float)placed.Part.ToFigureZ);
    }
}
