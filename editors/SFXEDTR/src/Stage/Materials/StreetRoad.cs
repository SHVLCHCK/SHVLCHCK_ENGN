// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A wet road of cut stones, in which the lamps and the windows of a street are mirrored.</summary>
internal sealed class StreetRoad
{
    private const float Thickness = 0.1f;

    /// <summary>The picture for the mirror is taken from here: as high as a head, in the middle of the road.</summary>
    private const float MirrorHeight = 1.4f;

    private const int MirrorPixels = 512;

    private readonly Material material;
    private readonly Mesh road;
    private readonly GraphicsDevice graphics;
    private readonly Surroundings surroundings = new() { Place = new Vector3(0f, MirrorHeight, 0f), Size = MirrorPixels };

    public StreetRoad(RoadEntry entry, float length, GraphicsDevice graphics)
    {
        this.graphics = graphics;
        road = graphics.CreateMesh(MeshData.CreateBox(new Vector3(entry.Width, Thickness, length)));
        material = new Material
        {
            Color = entry.Color,
            PatternColor = entry.GapColor,
            Pattern = MaterialPattern.Paving,
            PatternSize = entry.StoneSize,
            Bumps = 1f,
            Roughness = 0.8f,
            Wetness = entry.Wetness,
            IsPatternInWorld = true,
        };
        Vector3 corner = new(entry.StreetWidth / 2f, entry.StreetHeight, length / 2f);
        surroundings.SetRoom(corner * new Vector3(-1f, 0f, -1f), corner);
    }

    /// <summary>Gets whether <see cref="TakeMirror"/> was called.</summary>
    public bool IsMirrorTaken { get; private set; }

    /// <summary>
    /// Takes the picture that the road mirrors, on a small picture that nobody sees. Once is enough. So the light of the first effect does not stay in
    /// it.
    /// </summary>
    /// <param name="drawStreet">Draws the street without an effect.</param>
    public void TakeMirror(Action<Frame> drawStreet)
    {
        const int UnseenPixels = 16;

        IsMirrorTaken = true;
        using DrawnPicture unseen = new(graphics, UnseenPixels, UnseenPixels);
        unseen.Draw(drawStreet);
    }

    /// <summary>Draws the road. Its upper side is at height 0.</summary>
    public void Draw(Frame frame)
    {
        frame.UseSurroundings(surroundings);
        frame.Draw(new MeshInstance(road, material) { Position = new Vector3(0f, -Thickness / 2f, 0f) });
    }
}
