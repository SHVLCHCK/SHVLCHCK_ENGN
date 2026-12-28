// 261227_code
// 261227_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.CallASpade.Drawing;
using Shvlchck.Games.CallASpade.Files;
using Shvlchck.Games.CallASpade.Rules;
using Shvlchck.Graphics;

namespace Shvlchck.CallASpade.Tests.Drawing;

public sealed class MeshTests
{
    private static readonly LookFile Look = TestFiles.Game.Look;
    private static readonly TableFile Table = TestFiles.Game.Table;
    private static readonly ScreenSize TablePictureSize = new(256, 292);

    [Fact]
    public void ACardHasItsOwnPictureInFrontAndTheBackBehind()
    {
        ScreenSize picture = new(1792, 1232);
        PictureCell front = CardMeshes.GetCell(Look.Cards, new Card(CardKind.Digging, 3, Tool.Pick));
        Assert.Equal(new PictureCell { Column = 2, Row = 1 }, front);

        MeshData card = CardMeshes.Create(Table.Card, Look, front, picture);

        AssertUsesOnly(card, Vector3.UnitY, front, picture);
        AssertUsesOnly(card, -Vector3.UnitY, Look.Cards.Back, picture);
    }

    [Fact]
    public void TheBackIsNotMirrored()
    {
        MeshData card = CardMeshes.Create(Table.Card, Look, Look.Cards.Heap, new ScreenSize(1792, 1232));
        MeshVertex[] back = [.. card.Vertices.ToArray().Where(vertex => vertex.Normal == -Vector3.UnitY)];

        // Turned over from left to right, what was at the left comes to the right.
        Assert.True(back.MaxBy(vertex => vertex.Position.X).TextureCoordinates.X < back.MinBy(vertex => vertex.Position.X).TextureCoordinates.X);
        Assert.True(back.MinBy(vertex => vertex.Position.Z).TextureCoordinates.Y < back.MaxBy(vertex => vertex.Position.Z).TextureCoordinates.Y);
    }

    [Fact]
    public void EveryTriangleFacesTheWayOfItsNormal()
    {
        TableLayout layout = new(Table, TestFiles.Game.Dragging);
        MeshData[] shapes =
        [
            CardMeshes.Create(Table.Card, Look, Look.Cards.Heap, new ScreenSize(1792, 1232)),
            TableMeshes.CreateTable(Table, Look.Table, layout, TablePictureSize),
            TableMeshes.CreateHoleWalls(Table, Look.HoleWalls, layout),
            TableMeshes.CreateHoleBottom(Table.Holes.Radius, Look.HoleBottom),
            TableMeshes.CreateHoneyPiece(0.2f, 0.1f, Look.Honey),
        ];

        foreach (MeshData shape in shapes)
        {
            for (int index = 0; index < shape.Indices.Length; index += 3)
            {
                MeshVertex first = shape.Vertices[shape.Indices[index]];
                Vector3 second = shape.Vertices[shape.Indices[index + 1]].Position;
                Vector3 third = shape.Vertices[shape.Indices[index + 2]].Position;
                Vector3 facing = Vector3.Cross(second - first.Position, third - first.Position);
                Assert.True(Vector3.Dot(facing, first.Normal!.Value) > 0f, $"Triangle {index / 3} faces the wrong way.");
            }
        }
    }

    [Fact]
    public void NothingCoversAHole()
    {
        TableLayout layout = new(Table, TestFiles.Game.Dragging);
        MeshData table = TableMeshes.CreateTable(Table, Look.Table, layout, TablePictureSize);

        for (int hole = 0; hole < Duel.HoleCount; hole++)
        {
            Vector3 center = layout.GetHoleCenter(hole);
            bool isCovered = Enumerable.Range(0, table.Indices.Length / 3).Any(triangle => IsAbove(table, triangle, center));
            Assert.False(isCovered);
        }
    }

    private static void AssertUsesOnly(MeshData card, Vector3 normal, PictureCell cell, ScreenSize picture)
    {
        Vector2[] places =
        [
            .. card.Vertices.ToArray()
                .Where(vertex => vertex.Normal == normal)
                .Select(vertex => vertex.TextureCoordinates * new Vector2(picture.Width, picture.Height)),
        ];
        float left = cell.Column * Look.Cards.Width;
        float top = cell.Row * Look.Cards.Height;
        Assert.All(places, place =>
        {
            Assert.InRange(place.X, left, left + Look.Cards.Width);
            Assert.InRange(place.Y, top, top + Look.Cards.Height);
        });
        Assert.Equal(left + 0.5f, places.Min(place => place.X), 0.01f);
        Assert.Equal(top + Look.Cards.Height - 0.5f, places.Max(place => place.Y), 0.01f);
    }

    /// <summary>Looks from above whether a triangle lies over a place.</summary>
    private static bool IsAbove(MeshData shape, int triangle, Vector3 place)
    {
        float[] turns =
        [
            .. Enumerable.Range(0, 3).Select(corner =>
            {
                Vector3 from = shape.Vertices[shape.Indices[(triangle * 3) + corner]].Position;
                Vector3 to = shape.Vertices[shape.Indices[(triangle * 3) + ((corner + 1) % 3)]].Position;
                return ((to.X - from.X) * (place.Z - from.Z)) - ((to.Z - from.Z) * (place.X - from.X));
            }),
        ];
        return turns.All(turn => turn > 0.0001f) || turns.All(turn => turn < -0.0001f);
    }
}
