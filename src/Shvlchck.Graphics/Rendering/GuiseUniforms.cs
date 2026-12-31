// 261230_code
// 261230_documentation
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Graphics.Rendering;

/// <summary>What one thing in a guise tells its pixels, for GuiseNumbers.hlsli. The fields are in the same order there.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct GuiseUniforms
{
    /// <summary>The pattern, which is the same as on a <see cref="Silhouette"/>.</summary>
    public SilhouettePatternUniforms Pattern;

    /// <summary>Red, green, blue, and how wide the glowing border is.</summary>
    public Vector4 EdgeColor;

    /// <summary>The form, the way, the strength and the share.</summary>
    public Vector4 Look;

    /// <summary>The roughness, the char, the halo, and how many pieces the figure has.</summary>
    public Vector4 Border;

    /// <summary>How bright the thing is by itself, how strong its halo is, 1 for light, and 1 for haze.</summary>
    public Vector4 OwnLight;

    /// <summary>The middle of the figure, seen from the thing and turned with it. Then half the width of a sprite, or of its whole figure.</summary>
    public Vector4 MiddleOfFigure;

    /// <summary>The point where it begins, or the lamp. Then how far the lamp reaches.</summary>
    public Vector4 Source;

    /// <summary>The side that goes first, or the direction of a cone of light. Then how fast its edge gets dark. For a piece, how the sprite was turned.</summary>
    public Vector4 Way;

    /// <summary>Where the viewer is, or the way to them. Then 1 for a place.</summary>
    public Vector4 Viewer;

    /// <summary>How dark the cone begins, how high the light is for its width, the pixels in one unit, and 1 for something solid.</summary>
    public Vector4 Extra;

    /// <summary>The number of the piece, how ragged the pieces are, how much a way up counts, and how loose it is.</summary>
    public Vector4 Piece;
    public PieceSeeds Seeds;

    /// <param name="guise">The thing.</param>
    /// <param name="surroundings">What all things in a guise share.</param>
    public static GuiseUniforms From(in GuiseInstance guise, in GuiseSurroundings surroundings)
    {
        Guise look = guise.Look;
        ThingFrame thing = ThingFrame.Of(guise, surroundings.Camera);
        Vector3 center = look.Center ?? guise.Position;

        GuiseUniforms uniforms = new()
        {
            Pattern = SilhouettePatternUniforms.From(guise, center, surroundings.Camera),
            EdgeColor = new Vector4(look.Color.Red, look.Color.Green, look.Color.Blue, look.EdgeWidth),
            Look = new Vector4((float)look.Form, (float)look.Way, look.Strength, look.Share),
            Border = new Vector4(look.Roughness, look.Char, look.Halo, 0f),
            OwnLight = new Vector4(
                guise.IsMesh ? guise.Mesh.OwnLight : guise.Glow.Brightness,
                guise.Glow.Halo,
                guise.IsLit && surroundings.HasLight ? 1f : 0f,
                surroundings.HasHaze && (!guise.IsMesh || guise.Mesh.HasHaze) ? 1f : 0f),
            MiddleOfFigure = new Vector4(thing.FindPlace(center), FindHalfWidth(guise.Sprite)),
            Source = new Vector4(thing.FindPlace(look.Point ?? center), 1f),
            Way = new Vector4(thing.FindDirection(Vector3.Normalize(look.Side)), 0f),
            Viewer = surroundings.Camera.Eye is Vector3 eye ? new Vector4(eye, 1f) : new Vector4(-surroundings.Camera.Forward, 0f),
            Extra = new Vector4(0f, 1f, surroundings.PictureHeight / surroundings.Camera.GetViewHeightAt(guise.Position), guise.IsSolid ? 1f : 0f),
        };

        if (guise.Piece is BrokenPiece piece)
        {
            uniforms.TakePiece(guise, piece);
        }
        else if (look.Form == GuiseForm.InLight)
        {
            uniforms.PlaceLamp(look.Lamp!.Value, guise.Position, thing, isFlat: surroundings.Camera.Eye is null);
        }

        return uniforms;
    }

    private static float FindHalfWidth(in SpriteInstance sprite)
    {
        return sprite.Part.IsPart ? (float)sprite.Part.HalfWidth : MathF.Abs(sprite.Size.X) / 2f;
    }

    private void PlaceLamp(in Lamp lamp, Vector3 position, in ThingFrame thing, bool isFlat)
    {
        LampLight light = LampLight.From(lamp, weight: 1f);

        // With a flat camera, it makes no difference how near to the viewer the lamp is.
        Vector3 place = isFlat ? lamp.Position with { Z = position.Z } : lamp.Position;
        Source = new Vector4(thing.FindPlace(place), lamp.Reach);
        Way = new Vector4(thing.FindDirection(light.Direction), light.ConeScale);
        Extra.X = light.ConeOffset;
        Extra.Y = isFlat ? lamp.HeightForWidth : 1f;
    }

    private void TakePiece(in GuiseInstance guise, in BrokenPiece piece)
    {
        BreakPattern pattern = piece.Pattern;
        (float sine, float cosine) = MathF.SinCos(guise.RotationBeforeBreaking);
        Look.X = GuiseInstance.PieceForm;

        // The pieces are parts of the sprite as it was, however small they are now.
        Pattern.SpriteSize.X /= piece.Size;
        Pattern.SpriteSize.Y /= piece.Size;
        Border.W = pattern.Count;
        MiddleOfFigure = new Vector4(guise.MiddleBeforeBreaking, 0f, MiddleOfFigure.W);
        Way = new Vector4(cosine, sine, 0f, 0f);
        Piece = new Vector4(piece.Index, pattern.Raggedness, pattern.HeightWeight, piece.Looseness);
        pattern.Seeds.CopyTo(MemoryMarshal.CreateSpan(ref Unsafe.As<PieceSeeds, Vector2>(ref Seeds), BreakPattern.MostPieces));
    }

    /// <summary>The middle of each piece of a <see cref="BreakPattern"/>.</summary>
    [InlineArray(BreakPattern.MostPieces)]
    internal struct PieceSeeds
    {
        private Vector2 first;
    }
}
