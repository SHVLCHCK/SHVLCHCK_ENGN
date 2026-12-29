// 261229_code
// 261229_documentation
using System.Numerics;

namespace Shvlchck.Graphics.Rendering;

/// <summary>One sprite or mesh that the game asked to draw in a guise, or one piece of a broken sprite.</summary>
/// <param name="Look">What happens to the thing. A piece uses only its look and its border.</param>
/// <param name="Texture">The texture of the thing.</param>
/// <param name="Layer">Its draw layer.</param>
internal readonly record struct GuiseInstance(Guise Look, Texture Texture, int Layer)
{
    /// <summary>The number of the form for a piece, after those of <see cref="GuiseForm"/>.</summary>
    public const int PieceForm = 6;

    public bool IsMesh { get; init; }

    /// <summary>The mesh, when it is one.</summary>
    public MeshInstance Mesh { get; init; }

    /// <summary>The sprite, when it is one. That of a piece has moved already.</summary>
    public SpriteInstance Sprite { get; init; }

    /// <summary>How a sprite shines by itself.</summary>
    public Glow Glow { get; init; }

    /// <summary>Whether it takes the light of the world.</summary>
    public bool IsLit { get; init; }

    /// <summary>Whether it is a mesh that hides what is behind it.</summary>
    public bool IsSolid { get; init; }

    /// <summary>The piece, or null for a guise.</summary>
    public BrokenPiece? Piece { get; init; }

    /// <summary>Where the middle of the figure of a piece was, seen from the sprite in its first place, to the right and up.</summary>
    public Vector2 MiddleBeforeBreaking { get; init; }

    /// <summary>How far the sprite of a piece was turned in its first place.</summary>
    public float RotationBeforeBreaking { get; init; }

    public Vector3 Position => IsMesh ? Mesh.Position : Sprite.Center;

    public bool IsShimmer => Piece is null && Look.IsShimmer;

    /// <summary>Whether the thing throws a shadow. What is made of light does not.</summary>
    public bool ThrowsShadow => Piece is not null || Look.Form is GuiseForm.Dissolved or GuiseForm.BrokenSignal;

    /// <summary>Whether a mesh in this guise hides what is behind it, as it does without one.</summary>
    public static bool HidesWhatIsBehind(GuiseForm form)
    {
        return form is GuiseForm.Dissolved or GuiseForm.BrokenSignal;
    }
}
