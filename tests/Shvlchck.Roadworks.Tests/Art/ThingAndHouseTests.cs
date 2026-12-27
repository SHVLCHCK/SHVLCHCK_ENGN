// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Art;
using Shvlchck.Graphics;

namespace Shvlchck.Roadworks.Tests.Art;

public sealed class ThingAndHouseTests
{
    private static readonly Vector2[] LShape = [new(0f, 0f), new(0f, 20f), new(10f, 20f), new(10f, 8f), new(30f, 8f), new(30f, 0f)];

    public static TheoryData<string> KindNames => [.. TestFiles.Game.Scenery.Kinds.Keys];

    /// <summary>The plan of a track counts on these sizes when it keeps the road free.</summary>
    [Theory]
    [MemberData(nameof(KindNames))]
    public void AThingFacesOutwardAndIsNoLargerThanItsKindSays(string name)
    {
        ThingKind kind = TestFiles.Game.Scenery.Kinds[name];

        for (int seed = 0; seed < 5; seed++)
        {
            MeshVertex[] vertices = ThingShapes.Create(kind, kind.Colors[0], new RandomNumbers(seed)).ToVertices();
            (Vector3 lowest, Vector3 highest) = ShapeAssert.GetBox(vertices);

            ShapeAssert.TrianglesFaceWhereTheirNormalsPoint(vertices);
            Assert.InRange(highest.Y, kind.Height * 0.6f, kind.Height * 1.2f);
            Assert.InRange(lowest.Y, -kind.Height, 0.1f);

            // The sails of a windmill turn high above everything.
            if (kind.Shape != ThingShape.Windmill)
            {
                Assert.True(MathF.Max(highest.X, -lowest.X) <= kind.Width * 0.65f, $"It is {highest.X} and {lowest.X} wide.");
            }
        }
    }

    [Fact]
    public void EveryShapeIsUsedByAKind()
    {
        Assert.Empty(Enum.GetValues<ThingShape>().Except(TestFiles.Game.Scenery.Kinds.Values.Select(kind => kind.Shape)));
    }

    [Fact]
    public void AnOutlineIsCutIntoRectanglesThatCoverIt()
    {
        IReadOnlyList<FlatRectangle> rectangles = HouseOutline.FindRectangles(LShape);

        Assert.InRange(rectangles.Count, 2, 3);
        Assert.False(HouseOutline.HasNoInwardCorner(LShape));
        Assert.Equal(Vector2.Zero, new Vector2(rectangles.Min(part => part.Lowest.X), rectangles.Min(part => part.Lowest.Y)));
        Assert.Equal(new Vector2(30f, 20f), new Vector2(rectangles.Max(part => part.Highest.X), rectangles.Max(part => part.Highest.Y)));

        // Nothing sticks out into the corner that the house does not have.
        Assert.DoesNotContain(rectangles, part => part.Highest.X > 10.01f && part.Highest.Y > 8.01f);
    }

    [Theory]
    [InlineData("plaster")]
    [InlineData("brick")]
    [InlineData("slate")]
    public void AHouseHasARoofAboveItsWalls(string styleName)
    {
        HousePlace place = new(LShape, Bottom: -2f, Ground: 0f, Top: 9f, Street: new Vector2(15f, -5f));

        MeshVertex[] vertices = HouseShape.Create(place, TestFiles.Game.Scenery.Houses[styleName], new RandomNumbers(1)).ToVertices();

        (Vector3 lowest, Vector3 highest) = ShapeAssert.GetBox(vertices);
        ShapeAssert.TrianglesFaceWhereTheirNormalsPoint(vertices);
        Assert.InRange(highest.Y, 11f, 9f + TestFiles.Game.Scenery.Houses[styleName].MostRoofHeight + 2.5f);
        Assert.InRange(lowest.X, -2f, 0f);
        Assert.InRange(highest.X, 30f, 32f);
    }
}
