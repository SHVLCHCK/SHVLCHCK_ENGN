// 261230_code
// 261230_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Turns places of the world into places on a sprite or a mesh, which move and turn with it.</summary>
/// <param name="Position">The middle of the thing.</param>
/// <param name="Right">Which way its right side points in the world.</param>
/// <param name="Up">Which way its top points.</param>
/// <param name="Front">Which way its front points.</param>
internal readonly record struct ThingFrame(Vector3 Position, Vector3 Right, Vector3 Up, Vector3 Front)
{
    public static ThingFrame Of(in GuiseInstance guise, in CameraPose camera)
    {
        return guise.IsMesh
            ? OfMesh(guise.Mesh)
            : OfSprite(guise.Sprite, camera);
    }

    /// <summary>A pattern goes on from one part of a figure to the next, so it does not turn with them.</summary>
    public static ThingFrame OfSprite(in SpriteInstance sprite, in CameraPose camera)
    {
        return OfSprite(sprite.Center, sprite.Part.IsPart ? 0f : sprite.Rotation, sprite.Facing, camera);
    }

    public static ThingFrame OfSprite(Vector3 position, float rotation, SpriteFacing facing, in CameraPose camera)
    {
        (Vector3 right, Vector3 up) = facing switch
        {
            SpriteFacing.Camera => (camera.Right, camera.Up),
            SpriteFacing.Upright => (UprightAxis.FindRight(camera.Forward), Vector3.UnitY),
            _ => (Vector3.UnitX, Vector3.UnitY),
        };

        (float sine, float cosine) = MathF.SinCos(rotation);
        return new ThingFrame(position, (right * cosine) + (up * sine), (up * cosine) - (right * sine), Vector3.Cross(right, up));
    }

    /// <summary>Gives where a place of the world is on the thing, to its right, up and front.</summary>
    public Vector3 FindPlace(Vector3 inWorld)
    {
        return FindDirection(inWorld - Position);
    }

    /// <summary>Gives which way a direction of the world goes on the thing.</summary>
    public Vector3 FindDirection(Vector3 inWorld)
    {
        return new Vector3(Vector3.Dot(inWorld, Right), Vector3.Dot(inWorld, Up), Vector3.Dot(inWorld, Front));
    }

    private static ThingFrame OfMesh(in MeshInstance mesh)
    {
        Quaternion rotation = Quaternion.Normalize(mesh.Rotation);
        return new ThingFrame(
            mesh.Position,
            Vector3.Transform(Vector3.UnitX, rotation),
            Vector3.Transform(Vector3.UnitY, rotation),
            Vector3.Transform(Vector3.UnitZ, rotation));
    }
}
