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
    private readonly Material dry;
    private readonly Mesh road;
    private readonly GraphicsDevice graphics;
    private readonly Surroundings surroundings = CreateSurroundings();
    private readonly Surroundings surroundingsOfWeather = CreateSurroundings();
    private bool isMirrorTaken;
    private bool isMirrorOfWeatherTaken;

    public StreetRoad(RoadEntry entry, float length, GraphicsDevice graphics)
    {
        this.graphics = graphics;
        road = graphics.CreateMesh(MeshData.CreateBox(new Vector3(entry.Width, Thickness, length)));
        material = CreateMaterial(entry, entry.Wetness);
        dry = CreateMaterial(entry, wetness: 0f);
        Vector3 corner = new(entry.StreetWidth / 2f, entry.StreetHeight, length / 2f);
        Area = new PuddleArea(new Vector2(-entry.Width, -length) / 2f, new Vector2(entry.Width, length) / 2f, Height: 0f);
        surroundings.SetRoom(corner * new Vector3(-1f, 0f, -1f), corner);
        surroundingsOfWeather.SetRoom(corner * new Vector3(-1f, 0f, -1f), corner);
    }

    /// <summary>Gets the part of the road that puddles can mirror the street in.</summary>
    public PuddleArea Area { get; }

    /// <summary>Says whether <see cref="TakeMirror"/> was called, for the street with or without a weather. Their light differs.</summary>
    public bool IsMirrorTaken(bool hasWeather)
    {
        return hasWeather ? isMirrorOfWeatherTaken : isMirrorTaken;
    }

    /// <summary>
    /// Takes the picture that the road mirrors, on a small picture that nobody sees. Once is enough. So the light of the first effect does not stay in
    /// it.
    /// </summary>
    /// <param name="drawStreet">Draws the street without an effect.</param>
    /// <param name="hasWeather">Whether it is the street for a weather.</param>
    public void TakeMirror(Action<Frame> drawStreet, bool hasWeather)
    {
        const int UnseenPixels = 16;

        isMirrorTaken |= !hasWeather;
        isMirrorOfWeatherTaken |= hasWeather;
        using DrawnPicture unseen = new(graphics, UnseenPixels, UnseenPixels);
        unseen.Draw(drawStreet);
    }

    private static Surroundings CreateSurroundings()
    {
        return new Surroundings { Place = new Vector3(0f, MirrorHeight, 0f), Size = MirrorPixels };
    }

    private static Material CreateMaterial(RoadEntry entry, float wetness)
    {
        return new Material
        {
            Color = entry.Color,
            PatternColor = entry.GapColor,
            Pattern = MaterialPattern.Paving,
            PatternSize = entry.StoneSize,
            Bumps = 1f,
            Roughness = 0.8f,
            Wetness = wetness,
            IsPatternInWorld = true,
        };
    }

    /// <summary>Draws the road. Its upper side is at height 0.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="hasWeather">Whether a weather makes it wet. Without one, it is always wet.</param>
    public void Draw(Frame frame, bool hasWeather)
    {
        frame.UseSurroundings(hasWeather ? surroundingsOfWeather : surroundings);
        frame.Draw(new MeshInstance(road, hasWeather ? dry : material) { Position = new Vector3(0f, -Thickness / 2f, 0f) });
    }
}
