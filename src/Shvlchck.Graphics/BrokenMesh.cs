// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Breaking;

namespace Shvlchck.Graphics;

/// <summary>The solid pieces of a mesh that breaks. All of them together, before they move, are exactly the whole mesh.</summary>
/// <remarks>
/// Cutting takes some thousandths of a second, so make it while the game loads, for example once for each side from which a brick can be hit.
/// Draw each piece as an ordinary <see cref="MeshInstance"/>: at first at the place of the whole mesh plus <see cref="GetCenter"/>, and then
/// wherever it flies. It turns around its own middle.
/// </remarks>
public sealed class BrokenMesh : IDisposable
{
    private readonly Mesh[] meshes;
    private readonly CutPiece[] pieces;

    /// <summary>Cuts a mesh into pieces.</summary>
    /// <param name="device">The connection to the graphics card.</param>
    /// <param name="whole">The mesh, which must be closed and without dents, such as a box or a ball.</param>
    /// <param name="material">What it is made of.</param>
    /// <param name="hit">Where it was hit, seen from its center. The pieces of glass are smallest there.</param>
    /// <param name="insideColor">The color of the inside, by which the texture is multiplied.</param>
    /// <param name="seed">A number from 0 to 1 that makes these pieces different from others.</param>
    /// <param name="mostPieces">How many pieces there are at most, from 2 to <see cref="BreakPattern.MostPieces"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the number of pieces is outside of its range.</exception>
    /// <exception cref="ArgumentException">Thrown when another number is not an ordinary one, or the mesh is not closed.</exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the graphics card cannot take the pieces.
    /// </exception>
    public BrokenMesh(
        GraphicsDevice device, MeshData whole, BreakMaterial material, Vector3 hit, Color insideColor, float seed = 0f, int mostPieces = 18)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(whole);
        NumberCheck.ThrowIfNotFinite(hit, nameof(hit));
        NumberCheck.ThrowIfNotFinite(seed, nameof(seed));
        ArgumentOutOfRangeException.ThrowIfLessThan(mostPieces, 2);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(mostPieces, BreakPattern.MostPieces);

        Material = material;
        pieces = MeshCutter.Cut(whole, SolidSeeds.Place(whole, material, hit, seed, mostPieces), insideColor);
        meshes = new Mesh[pieces.Length];

        for (int index = 0; index < pieces.Length; index++)
        {
            meshes[index] = device.CreateMesh(pieces[index].Data);
        }
    }

    /// <summary>Gets how many pieces there are.</summary>
    public int Count => meshes.Length;

    /// <summary>Gets what it is made of.</summary>
    public BreakMaterial Material { get; }

    /// <summary>Gives the mesh of a piece, whose center is the middle of the piece.</summary>
    public Mesh GetMesh(int piece)
    {
        return meshes[piece];
    }

    /// <summary>Gives where the middle of a piece is, seen from the center of the whole mesh.</summary>
    public Vector3 GetCenter(int piece)
    {
        return pieces[piece].Center;
    }

    /// <summary>Gives how large a piece is, in cubic units of the world.</summary>
    public float GetVolume(int piece)
    {
        return pieces[piece].Volume;
    }

    /// <summary>Frees the memory that the pieces take on the graphics card. They cannot be drawn after this.</summary>
    public void Dispose()
    {
        foreach (Mesh mesh in meshes)
        {
            mesh.Dispose();
        }
    }
}
