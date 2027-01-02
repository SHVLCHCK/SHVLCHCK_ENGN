// 270102_code
// 261229_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>Finds the mistakes in what a game wants to draw, so that <see cref="Frame"/> can stop them where they are made.</summary>
internal static class DrawableCheck
{
    /// <summary>Checks that a mesh instance is complete and has a place, a size and a direction.</summary>
    /// <exception cref="ArgumentException">
    /// Thrown when something is missing or a number is not possible.
    /// </exception>
    public static void ThrowIfWrong(in MeshInstance mesh)
    {
        if (mesh.Mesh is null || mesh.Texture is null)
        {
            throw new ArgumentException(
                "The mesh instance has no mesh or no texture. Create it with new MeshInstance(mesh, texture).", nameof(mesh));
        }

        NumberCheck.ThrowIfNotFinite(mesh.Position, nameof(mesh.Position));
        NumberCheck.ThrowIfNotFinite(mesh.Scale, nameof(mesh.Scale));
        NumberCheck.ThrowIfNotRotation(mesh.Rotation, nameof(mesh.Rotation));

        BrightLight.ThrowIfNotBrightness(mesh.OwnLight, nameof(mesh.OwnLight));

        if (mesh.Scale.X < 0f || mesh.Scale.Y < 0f || mesh.Scale.Z < 0f)
        {
            throw new ArgumentException(
                $"The scale is {mesh.Scale}, but no part of it can be below 0, because that turns a mesh inside out.",
                nameof(mesh));
        }
    }

    /// <summary>Checks that a texture still exists and belongs to the device that draws.</summary>
    /// <param name="texture">The texture.</param>
    /// <param name="device">The device that draws, or null in tests without one.</param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when it belongs to another device.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when it was freed.
    /// </exception>
    public static void ThrowIfUnusable(Texture texture, GraphicsDevice? device)
    {
        ThrowIfFromAnotherDevice(texture.Device, device);
        ThrowIfFreed(texture, "The game called Dispose on it. Free a texture only when nothing draws it anymore.");
    }

    /// <summary>Checks that a mesh still exists and belongs to the device that draws.</summary>
    /// <param name="mesh">The mesh.</param>
    /// <param name="device">The device that draws, or null in tests without one.</param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when it belongs to another device.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when it was freed.
    /// </exception>
    public static void ThrowIfUnusable(Mesh mesh, GraphicsDevice? device)
    {
        ThrowIfFromAnotherDevice(mesh.Device, device);
        ThrowIfFreed(mesh, "The game called Dispose on it. Free a mesh only when nothing draws it anymore.");
    }

    /// <summary>Looks through a whole list for something that was freed after it was drawn.</summary>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when something on it no longer exists.
    /// </exception>
    public static void ThrowIfSomethingWasFreed(DrawList list)
    {
        const string Remedy = "It was freed after it was drawn on this picture. Free it in the game's Update method instead.";

        foreach (Texture texture in list.SpriteTextures)
        {
            ThrowIfFreed(texture, Remedy);
        }

        foreach (MeshInstance mesh in list.Meshes)
        {
            ThrowIfFreed(mesh.Mesh, Remedy);
            ThrowIfFreed(mesh.Texture, Remedy);
        }

        foreach (ref readonly SilhouetteInstance silhouette in list.Silhouettes)
        {
            ThrowIfFreed(silhouette.Texture, Remedy);

            if (silhouette.IsMesh)
            {
                ThrowIfFreed(silhouette.Mesh.Mesh, Remedy);
            }
        }

        foreach (ref readonly WaterInstance water in list.Waters)
        {
            if (water.Mesh is not null)
            {
                ThrowIfFreed(water.Mesh, Remedy);
            }
        }

        foreach (ref readonly GuiseInstance guise in list.Guises)
        {
            ThrowIfFreed(guise.Texture, Remedy);

            if (guise.IsMesh)
            {
                ThrowIfFreed(guise.Mesh.Mesh, Remedy);
            }
        }

        foreach (ref readonly LivingPicture picture in list.LivingPictures)
        {
            ThrowIfFreed(picture.Texture, Remedy);
        }

        foreach (ref readonly DeepPicture picture in list.DeepPictures)
        {
            ThrowIfFreed(picture.Texture, Remedy);
            ThrowIfFreed(picture.Guide, Remedy);
        }

        foreach (Texture texture in list.FreeSpriteTextures)
        {
            ThrowIfFreed(texture, Remedy);
        }

        foreach (Texture? texture in list.ReliefTextures)
        {
            if (texture is not null)
            {
                ThrowIfFreed(texture, Remedy);
            }
        }

        if (list.HasFlatThings)
        {
            foreach (ref readonly JellyInstance jelly in list.Flat!.Jellies)
            {
                ThrowIfFreed(jelly.Texture, Remedy);
            }
        }

        if (list.HasFoliage)
        {
            ThrowIfFreed(list.Foliage!, Remedy);
        }
    }

    private static void ThrowIfFreed(FoliageList foliage, string remedy)
    {
        foreach (ref readonly CopiedMeshInstance mesh in foliage.CopiedMeshes)
        {
            ThrowIfFreed(mesh.Mesh.Mesh, remedy);
            ThrowIfFreed(mesh.Mesh.Texture, remedy);
            ThrowIfFreed(mesh.Mesh.Copies, remedy);
        }

        foreach (ref readonly GrassInstance grass in foliage.Grasses)
        {
            ThrowIfFreed(grass.Field, remedy);
        }

        foreach (ref readonly FlagInstance flag in foliage.Flags)
        {
            ThrowIfFreed(flag.Texture, remedy);
        }
    }

    /// <summary>Checks that copies of a mesh still exist and belong to the device that draws.</summary>
    /// <param name="copies">The copies.</param>
    /// <param name="device">The device that draws, or null in tests without one.</param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when they belong to another device.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when they were freed.
    /// </exception>
    public static void ThrowIfUnusable(MeshCopies copies, GraphicsDevice? device)
    {
        ThrowIfFromAnotherDevice(copies.Device, device);
        ThrowIfFreed(copies, "The game called Dispose on them. Free copies only when nothing draws them anymore.");
    }

    /// <summary>Checks that a field of grass still exists and belongs to the device that draws.</summary>
    /// <param name="field">The field.</param>
    /// <param name="device">The device that draws, or null in tests without one.</param>
    /// <exception cref="InvalidOperationException">
    /// Thrown when it belongs to another device.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when it was freed.
    /// </exception>
    public static void ThrowIfUnusable(GrassField field, GraphicsDevice? device)
    {
        ThrowIfFromAnotherDevice(field.Device, device);
        ThrowIfFreed(field, "The game called Dispose on it. Free grass only when nothing draws it anymore.");
    }

    private static void ThrowIfFreed(MeshCopies copies, string remedy)
    {
        if (copies.IsFreed)
        {
            throw CreateFreedError(nameof(MeshCopies), $"This list of {copies.Count} copies", remedy);
        }
    }

    private static void ThrowIfFreed(GrassField field, string remedy)
    {
        if (field.IsFreed)
        {
            throw CreateFreedError(nameof(GrassField), $"This field with {field.BladeCount} blades of grass", remedy);
        }
    }

    public static void ThrowIfFreed(Texture texture, string remedy)
    {
        if (texture.IsFreed)
        {
            throw CreateFreedError(nameof(Texture), $"This {texture.Width} by {texture.Height} texture", remedy);
        }
    }

    private static void ThrowIfFreed(Mesh mesh, string remedy)
    {
        if (mesh.IsFreed)
        {
            throw CreateFreedError(nameof(Mesh), $"This mesh with {mesh.IndexCount / 3} triangles", remedy);
        }
    }

    private static ObjectDisposedException CreateFreedError(string type, string description, string remedy)
    {
        return new ObjectDisposedException(type, $"{description} no longer exists. {remedy}");
    }

    private static void ThrowIfFromAnotherDevice(GraphicsDevice owner, GraphicsDevice? device)
    {
        if (owner != device)
        {
            throw new InvalidOperationException(
                "This texture, mesh, grass or list of copies was made with another GraphicsDevice. Make them in the game's Load "
                    + "method, which runs again each time the game starts.");
        }
    }
}
