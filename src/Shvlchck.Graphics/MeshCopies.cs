// 261229_code
// 261229_documentation
using System.Runtime.InteropServices;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Graphics.Sdl3;

namespace Shvlchck.Graphics;

/// <summary>
/// The places of many copies of a mesh, such as all trees of a wood. Create them with <see cref="GraphicsDevice.CreateMeshCopies"/>, and draw
/// them all at once with a <see cref="CopiedMesh"/>.
/// </summary>
/// <remarks>
/// Several meshes can stand at the same places, such as the trunks and the leaves of trees. Copies far outside the picture are left out,
/// a group of neighbors at a time.
/// </remarks>
public sealed unsafe class MeshCopies : IDisposable, ICardMemory
{
    /// <summary>The most copies that one object can have.</summary>
    public const int MostCopies = 1_000_000;

    /// <summary>How many neighbors are drawn or left out together.</summary>
    private const int CopiesInGroup = 64;

    private readonly List<CopyGroup> groups = [];
    private readonly InstanceBuffer<GpuMeshCopy> buffer;
    private GpuMeshCopy[] copies = [];
    private bool isOnCard;

    internal MeshCopies(GraphicsDevice device, ReadOnlySpan<MeshCopy> copies)
    {
        Device = device;
        buffer = new InstanceBuffer<GpuMeshCopy>(device);
        MeshCopy[] sorted = copies.ToArray();
        CopySorter.PutNeighborsTogether(sorted, CopiesInGroup);
        Replace(sorted);
    }

    /// <summary>Gets how many copies there are.</summary>
    public int Count { get; private set; }

    /// <summary>The graphics device that made them.</summary>
    internal GraphicsDevice Device { get; }

    internal bool IsFreed { get; private set; }

    /// <summary>Neighbors that are drawn or left out together, in the order of the copies.</summary>
    internal ReadOnlySpan<CopyGroup> Groups => CollectionsMarshal.AsSpan(groups);

    /// <summary>The copies on the graphics card, after <see cref="Upload"/>.</summary>
    internal SdlGpuBuffer* Handle => buffer.Handle;

    /// <summary>Puts other copies in the place of all of them, for things that move. It makes no garbage once there were as many before.</summary>
    /// <remarks>
    /// Copies that follow each other in the list are left out together, so neighbors should be close in it. A picture shows only the last ones
    /// that it was given.
    /// </remarks>
    /// <param name="newCopies">Any number of copies, also none. This object does not keep the list.</param>
    /// <exception cref="ArgumentException">Thrown when there are too many, or when one of their numbers is not possible.</exception>
    /// <exception cref="ObjectDisposedException">Thrown when these copies were freed.</exception>
    public void Replace(ReadOnlySpan<MeshCopy> newCopies)
    {
        ObjectDisposedException.ThrowIf(IsFreed, this);

        if (newCopies.Length > MostCopies)
        {
            throw new ArgumentException($"There are {newCopies.Length} copies, but the most is {MostCopies}. Split them up.", nameof(newCopies));
        }

        foreach (ref readonly MeshCopy copy in newCopies)
        {
            copy.ThrowIfImpossible();
        }

        if (copies.Length < newCopies.Length)
        {
            copies = new GpuMeshCopy[newCopies.Length];
        }

        groups.Clear();

        for (int first = 0; first < newCopies.Length; first += CopiesInGroup)
        {
            groups.Add(CopyGroup.Around(newCopies.Slice(first, Math.Min(CopiesInGroup, newCopies.Length - first)), first));
        }

        for (int index = 0; index < newCopies.Length; index++)
        {
            copies[index] = GpuMeshCopy.From(newCopies[index]);
        }

        Count = newCopies.Length;
        isOnCard = false;
    }

    /// <summary>Frees the memory that the copies take on the graphics card. They cannot be drawn after this. The mesh stays.</summary>
    public void Dispose()
    {
        if (!IsFreed)
        {
            IsFreed = true;
            Device.Free(this);
        }
    }

    /// <summary>Brings the copies to the graphics card if they are new. Do this before drawing starts.</summary>
    internal void Upload(SdlGpuCommandBuffer* commandBuffer)
    {
        if (isOnCard || Count == 0)
        {
            return;
        }

        copies.AsSpan(0, Count).CopyTo(buffer.Map(Count));
        buffer.Upload(commandBuffer, Count);
        isOnCard = true;
    }

    void ICardMemory.Release()
    {
        buffer.Dispose();
    }
}
