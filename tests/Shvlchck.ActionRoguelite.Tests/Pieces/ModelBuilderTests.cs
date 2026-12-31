// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Pieces;
using Shvlchck.Graphics;

namespace Shvlchck.ActionRoguelite.Tests.Pieces;

/// <summary>How simple shapes become the things that stand around.</summary>
public sealed class ModelBuilderTests
{
    private const float Line = 0.05f;

    [Theory]
    [InlineData("Box")]
    [InlineData("Roof")]
    [InlineData("Round")]
    [InlineData("Ball")]
    public void APieceIsAsLargeAsItsFileSaysAndItsLineIsALittleLarger(string shape)
    {
        IReadOnlyList<ModelSurface> surfaces = Build(CreatePiece(Enum.Parse<PieceShape>(shape)));

        (Vector3 low, Vector3 high) = Measure(surfaces.Single(surface => !surface.Kind.IsLine));
        (Vector3 lineLow, Vector3 lineHigh) = Measure(surfaces.Single(surface => surface.Kind.IsLine));

        AssertNear(new Vector3(-1f, 0f, -0.5f), low);
        AssertNear(new Vector3(1f, 3f, 0.5f), high);
        Assert.True(lineLow.X < low.X && lineHigh.X > high.X && lineHigh.Y > high.Y, "The line has to be around the piece.");
        Assert.True(lineHigh.X - high.X < Line * 2f, "The line is too wide.");
    }

    /// <summary>Whatever looks alike is one shape, so that a room with fifty things stays quick to draw.</summary>
    [Fact]
    public void PiecesThatLookAlikeAreOneShape()
    {
        ModelPiece box = CreatePiece(PieceShape.Box);

        IReadOnlyList<ModelSurface> surfaces = Build(box, box with { At = [3f, 0f, 0f] }, box with { Glows = true }, box with { Picture = "wood.png" });

        Assert.Equal(4, surfaces.Count);
        Assert.Single(surfaces, surface => surface.Kind.IsLine);
    }

    [Fact]
    public void AModelWithoutALineHasNone()
    {
        ModelBuilder builder = new(Line, Color.Black, 1f);

        builder.Add(new PieceModel { Pieces = [CreatePiece(PieceShape.Box)], Line = 0f }, Vector3.Zero);

        Assert.DoesNotContain(builder.Create(), surface => surface.Kind.IsLine);
    }

    [Fact]
    public void AModelIsMovedAndMadeLarger()
    {
        ModelBuilder builder = new(Line, Color.Black, 1f);

        builder.Add(new PieceModel { Pieces = [CreatePiece(PieceShape.Box)], Line = 0f }, new Vector3(10f, 0f, 0f), degrees: 90f, size: 2f);

        (Vector3 low, Vector3 high) = Measure(Assert.Single(builder.Create()));
        AssertNear(new Vector3(9f, 0f, -2f), low);
        AssertNear(new Vector3(11f, 6f, 2f), high);
    }

    private static ModelPiece CreatePiece(PieceShape shape)
    {
        return new ModelPiece { Shape = shape, At = [0f, 0f, 0f], Size = [2f, 3f, 1f], Color = Color.White };
    }

    private static IReadOnlyList<ModelSurface> Build(params IReadOnlyList<ModelPiece> pieces)
    {
        ModelBuilder builder = new(Line, Color.Black, 1f);
        builder.Add(new PieceModel { Pieces = pieces }, Vector3.Zero);
        return builder.Create();
    }

    private static (Vector3 Low, Vector3 High) Measure(ModelSurface surface)
    {
        Vector3[] places = [.. surface.Shape.Vertices.ToArray().Select(vertex => vertex.Position)];
        return (places.Aggregate(Vector3.Min), places.Aggregate(Vector3.Max));
    }

    private static void AssertNear(Vector3 expected, Vector3 actual)
    {
        Assert.True(Vector3.Distance(expected, actual) < 0.06f, $"{actual} is not near {expected}.");
    }
}
