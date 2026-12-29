// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>The ground of a meadow: level in the middle, where the camera is, with hills around it.</summary>
/// <param name="hillHeight">How high the hills are.</param>
internal sealed class MeadowLand(float hillHeight)
{
    /// <summary>Up to here it is almost level, so that the camera never goes into a hill.</summary>
    private const float LevelRadius = 13f;
    private const float FullHillsRadius = 55f;
    private const float HillLength = 26f;

    /// <summary>Even level ground is a little uneven, or a ball would never roll by itself.</summary>
    private const float Unevenness = 0.12f;
    private const float UnevenLength = 5f;

    /// <summary>Gives how high the ground is.</summary>
    /// <param name="place">The X and Z.</param>
    public float FindHeight(Vector2 place)
    {
        float hills = HeightNoise.Smooth((place.Length() - LevelRadius) / (FullHillsRadius - LevelRadius));
        float uneven = (HeightNoise.Find(place / UnevenLength) - 0.5f) * Unevenness;
        return uneven + (hills * hillHeight * HeightNoise.Find((place / HillLength) + new Vector2(3.3f, 8.1f)));
    }

    /// <summary>Gives a place on the ground.</summary>
    public Vector3 FindPlace(float x, float z)
    {
        return new Vector3(x, FindHeight(new Vector2(x, z)), z);
    }

    /// <summary>Finds which place of the ground is at a spot of the view.</summary>
    /// <param name="camera">The camera.</param>
    /// <param name="spot">The spot, in pixels.</param>
    /// <param name="view">The size of the view.</param>
    /// <param name="above">How far above the ground it is.</param>
    /// <returns>The place, or null above the horizon.</returns>
    public Vector3? FindBelow(Camera camera, Vector2 spot, ScreenSize view, float above)
    {
        const int Searches = 6;
        Vector3? found = null;
        float height = above;

        for (int search = 0; search < Searches; search++)
        {
            found = camera.ScreenToGround(spot, view, height);

            if (found is not Vector3 place)
            {
                return null;
            }

            height = FindHeight(new Vector2(place.X, place.Z)) + above;
        }

        return found;
    }

    /// <summary>Gives the way that the ground looks. Its X and Z point down the slope.</summary>
    public Vector3 FindNormal(Vector2 place)
    {
        const float Near = 0.2f;
        return Vector3.Normalize(new Vector3(
            FindHeight(place - new Vector2(Near, 0f)) - FindHeight(place + new Vector2(Near, 0f)),
            2f * Near,
            FindHeight(place - new Vector2(0f, Near)) - FindHeight(place + new Vector2(0f, Near))));
    }

    /// <summary>Makes a square of the ground. Its triangles are small in the middle and large far away.</summary>
    /// <param name="half">How far it reaches to each side.</param>
    /// <param name="steps">How many triangles there are from the middle to a side.</param>
    public MeshData CreateMesh(float half, int steps)
    {
        int perSide = (steps * 2) + 1;
        MeshVertex[] corners = new MeshVertex[perSide * perSide];
        List<int> indices = [];

        for (int index = 0; index < corners.Length; index++)
        {
            int column = index % perSide;
            int row = index / perSide;
            Vector2 place = new(FindDistance(column), FindDistance(row));
            corners[index] = new MeshVertex(FindPlace(place.X, place.Y), Vector2.Zero, Color.White) { Normal = FindNormal(place) };

            if (column < perSide - 1 && row < perSide - 1)
            {
                indices.AddRange([index, index + perSide, index + perSide + 1, index, index + perSide + 1, index + 1]);
            }
        }

        return new MeshData(corners, [.. indices]);

        float FindDistance(int step)
        {
            float share = (float)(step - steps) / steps;
            return half * share * MathF.Abs(share);
        }
    }
}
