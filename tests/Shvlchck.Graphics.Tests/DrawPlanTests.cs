// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics.Tests;

public sealed class DrawPlanTests
{
    private readonly Frame frame = FakeGraphics.CreateFrame();
    private readonly DrawPlan plan = new();
    private readonly SpriteSheet sheet = FakeGraphics.CreateSheet();
    private readonly SpriteSheet otherSheet = FakeGraphics.CreateSheet();

    [Fact]
    public void AnEmptyFrameNeedsNoCommands()
    {
        Build();

        Assert.Empty(plan.Batches.ToArray());
        Assert.Empty(plan.SpriteOrder.ToArray());
    }

    [Fact]
    public void SpritesWithTheSameTextureAreDrawnTogether()
    {
        for (int count = 0; count < 100; count++)
        {
            DrawSprite(sheet, z: count % 7);
        }

        Build();

        Assert.Equal([new DrawBatch(DrawKind.Sprite, First: 0, Count: 100, ClearsDepth: false)], plan.Batches.ToArray());
    }

    /// <summary>They need other shaders than the rest, but still keep their order.</summary>
    [Fact]
    public void SpritesThatTakeLightAreDrawnApart()
    {
        frame.Draw(new Sprite(sheet));
        frame.Draw(new Sprite(sheet) { IsLit = true });
        frame.Draw(new Sprite(sheet) { IsLit = true });
        frame.Draw(new Sprite(sheet));

        Build();

        Assert.Equal([(1, false), (2, true), (1, false)], plan.Batches.ToArray().Select(batch => (batch.Count, batch.IsLit)));
        Assert.Equal([0, 1, 2, 3], plan.SpriteOrder.ToArray());
    }

    [Fact]
    public void SpritesAreDrawnFromBackToFront()
    {
        DrawSprite(sheet, z: 2f);
        DrawSprite(sheet, z: -3f);
        DrawSprite(sheet, z: 0f);

        Build();

        Assert.Equal([1, 2, 0], plan.SpriteOrder.ToArray());
    }

    /// <summary>A sign on the ground may reach farther to the viewer than the feet of somebody who stands on it.</summary>
    [Fact]
    public void WhatIsBelowOthersIsDrawnBeforeThemInTheOrderOfDrawing()
    {
        DrawSprite(sheet, z: -3f);
        frame.Draw(new Painting(PaintingPattern.Circle, Vector2.One) { Position = new Vector3(0f, 0f, 2f), IsBelowOthers = true });
        frame.Draw(new Ribbon { IsBelowOthers = true }, [new RibbonEdge(Vector3.Zero, Vector3.UnitX, default), new RibbonEdge(Vector3.UnitY, Vector3.One, default)]);
        frame.Draw(new Painting(PaintingPattern.Circle, Vector2.One) { Position = new Vector3(0f, 0f, 1f) });

        Build();

        Assert.Equal([DrawKind.Painting, DrawKind.Sprite, DrawKind.Painting], plan.Batches.ToArray().Select(batch => batch.Kind));
        Assert.Equal([0, 1, 2], plan.PaintingOrder.ToArray());
    }

    [Fact]
    public void SpritesAtTheSameDepthKeepTheirOrder()
    {
        DrawSprite(sheet);
        DrawSprite(otherSheet);
        DrawSprite(sheet);

        Build();

        Assert.Equal([0, 1, 2], plan.SpriteOrder.ToArray());
        Assert.Equal(3, plan.Batches.Length);
    }

    [Fact]
    public void AHigherLayerIsDrawnLaterWhateverItsDepth()
    {
        DrawSprite(sheet, z: -9f, layer: 1);
        DrawSprite(sheet, z: 9f, layer: 0);
        DrawSprite(sheet, z: 0f, layer: -1);

        Build();

        Assert.Equal([2, 1, 0], plan.SpriteOrder.ToArray());
    }

    [Fact]
    public void SolidMeshesComeFirstSoThatTheyCanHideSprites()
    {
        DrawSprite(sheet, z: -5f);
        frame.Draw(FakeGraphics.CreateMesh(z: 5f));

        Build();

        Assert.Equal([DrawKind.SolidMesh, DrawKind.Sprite], GetKinds());
    }

    [Fact]
    public void SeeThroughMeshesAreSortedAmongTheSprites()
    {
        DrawSprite(sheet, z: 2f);
        DrawSprite(sheet, z: -2f);
        frame.Draw(FakeGraphics.CreateMesh(isSeeThrough: true));

        Build();

        Assert.Equal([DrawKind.Sprite, DrawKind.SeeThroughMesh, DrawKind.Sprite], GetKinds());
        Assert.Equal([1, 0], plan.SpriteOrder.ToArray());
    }

    [Fact]
    public void ALayerAboveASolidMeshForgetsItsDepth()
    {
        frame.Draw(FakeGraphics.CreateMesh(layer: 0));
        DrawSprite(sheet, layer: 0);
        DrawSprite(sheet, layer: 1);
        DrawSprite(sheet, layer: 2);

        Build();

        // The last two layers have no solid meshes, so one clearing is enough for both.
        Assert.Equal(
            [
                new DrawBatch(DrawKind.SolidMesh, First: 0, Count: 1, ClearsDepth: false),
                new DrawBatch(DrawKind.Sprite, First: 0, Count: 1, ClearsDepth: false),
                new DrawBatch(DrawKind.Sprite, First: 1, Count: 2, ClearsDepth: true),
            ],
            plan.Batches.ToArray());
    }

    [Fact]
    public void SolidMeshesInTwoLayersNeedSeparateDepths()
    {
        frame.Draw(FakeGraphics.CreateMesh(layer: 1));
        frame.Draw(FakeGraphics.CreateMesh(layer: 0));

        Build();

        Assert.Equal(
            [
                new DrawBatch(DrawKind.SolidMesh, First: 1, Count: 1, ClearsDepth: false),
                new DrawBatch(DrawKind.SolidMesh, First: 0, Count: 1, ClearsDepth: true),
            ],
            plan.Batches.ToArray());
    }

    [Fact]
    public void LayersWithoutMeshesNeverClearTheDepth()
    {
        DrawSprite(sheet, layer: 0);
        DrawSprite(sheet, layer: 5);

        Build();

        Assert.Equal([new DrawBatch(DrawKind.Sprite, First: 0, Count: 2, ClearsDepth: false)], plan.Batches.ToArray());
    }

    [Fact]
    public void AMeshIsSeeThroughBecauseOfItsTintTextureOrVertices()
    {
        MeshInstance solid = FakeGraphics.CreateMesh();
        frame.Draw(solid);
        frame.Draw(FakeGraphics.CreateMesh(isSeeThrough: true));
        frame.Draw(solid with { Texture = FakeGraphics.CreateTexture(isSeeThrough: true) });
        unsafe
        {
            frame.Draw(solid with { Mesh = new Mesh(null!, null, null, indexCount: 3, isSeeThrough: true, levelArea: null) });
        }

        Assert.Equal(
            [DrawKind.SolidMesh, DrawKind.SeeThroughMesh, DrawKind.SeeThroughMesh, DrawKind.SeeThroughMesh],
            frame.DrawList.Items.ToArray().Select(item => item.Kind));
    }

    [Fact]
    public void WithoutEffectsEverythingIsInOnePart()
    {
        frame.Draw(FakeGraphics.CreateMesh(layer: 0));
        DrawSprite(sheet, layer: 1, glow: new Glow(1f, 1f));

        Build();

        Assert.Equal(new DrawPart(0, 2), plan.MainPart);
        Assert.Equal(0, plan.PartAboveEffects.BatchCount);
        Assert.Equal(0, plan.PartWithGlow.BatchCount);
        Assert.False(plan.HasHalo);
    }

    [Fact]
    public void LayersAboveTheEffectsStartAPartWithoutAnyDepth()
    {
        frame.Draw(FakeGraphics.CreateMesh(layer: 3));
        DrawSprite(sheet, layer: 3);
        DrawSprite(sheet, layer: 4);
        frame.Draw(FakeGraphics.CreateMesh(layer: 5));
        DrawSprite(sheet, layer: 6);

        Build(lastLayerWithEffects: 3);

        Assert.Equal(new DrawPart(0, 2), plan.MainPart);
        Assert.Equal(new DrawPart(2, 3), plan.PartAboveEffects);
        Assert.False(plan.Batches[2].ClearsDepth);
        Assert.True(plan.Batches[4].ClearsDepth);
    }

    [Fact]
    public void AllLayersCanBeAboveTheEffects()
    {
        DrawSprite(sheet, layer: 0, glow: new Glow(1f, 1f));

        Build(lastLayerWithEffects: -1);

        Assert.Equal(0, plan.MainPart.BatchCount);
        Assert.Equal(new DrawPart(0, 1), plan.PartAboveEffects);
        Assert.Equal(0, plan.PartWithGlow.BatchCount);
        Assert.False(plan.HasHalo);
    }

    [Fact]
    public void WhatIsBelowTheFirstLayerThatShinesIsNotDrawnTwice()
    {
        DrawSprite(sheet, layer: 0);
        DrawSprite(otherSheet, layer: 1);
        DrawSprite(sheet, layer: 1, glow: new Glow(1f));
        DrawSprite(otherSheet, layer: 2);

        Build(lastLayerWithEffects: int.MaxValue);

        Assert.Equal(new DrawPart(1, 3), plan.PartWithGlow);
        Assert.False(plan.HasHalo);
    }

    [Fact]
    public void EachSpriteKeepsItsOwnGlow()
    {
        DrawSprite(sheet);
        DrawSprite(sheet);
        Assert.Empty(frame.DrawList.Glows.ToArray());

        DrawSprite(sheet, glow: new Glow(0.5f, 0.25f));
        DrawSprite(sheet);

        Assert.Equal([default, default, new Glow(0.5f, 0.25f), default], frame.DrawList.Glows.ToArray());
        frame.DrawList.Clear();
        Assert.Empty(frame.DrawList.Glows.ToArray());
    }

    [Theory]
    [InlineData(0.5f, 1)]
    [InlineData(24f, 1)]
    [InlineData(25f, 2)]
    [InlineData(100f, 4)]
    [InlineData(100000f, 6)]
    public void ALargerHaloIsBlurredOnASmallerPicture(float reach, int halvings)
    {
        Assert.Equal(halvings, BlurredHalo.CountHalvings(reach));
    }

    [Fact]
    public void WhatBendsThePictureComesLastOnItsLayerAndNeighborsShareAPicture()
    {
        frame.Draw(CreateBend(layer: 0));
        DrawSprite(sheet, z: 5f);
        frame.Draw(CreateBend(layer: 0));
        frame.Draw(CreateBend(layer: 1));
        frame.Draw(FakeGraphics.CreateMesh(layer: 0));

        Build();

        Assert.Equal([DrawKind.SolidMesh, DrawKind.Sprite, DrawKind.Bend, DrawKind.Bend, DrawKind.Bend], GetKinds());
        Assert.Equal([false, false, true, false, true], plan.Batches.ToArray().Select(batch => batch.NeedsPictureBehind));
        Assert.Equal([false, false, false, false, true], plan.Batches.ToArray().Select(batch => batch.ClearsDepth));
    }

    [Fact]
    public void AShiningMeshCountsOnlyInBrightLight()
    {
        DrawSprite(sheet);
        frame.Draw(FakeGraphics.CreateMesh(layer: 1) with { OwnLight = 2f });

        plan.Build(frame.DrawList, frame.CameraPose, int.MaxValue, GlowSearch.Sprites);
        Assert.Equal(0, plan.PartWithGlow.BatchCount);

        plan.Build(frame.DrawList, frame.CameraPose, int.MaxValue, GlowSearch.SpritesAndMeshes);
        Assert.Equal(new DrawPart(1, 1), plan.PartWithGlow);
    }

    /// <summary>Two people who stand close together must not mix their arms and legs, however far those reach to the front or the back.</summary>
    [Fact]
    public void ThePartsOfAFigureStayTogether()
    {
        SpriteFigure near = new(new Vector3(0f, 0f, 0.1f), Width: 1f);
        SpriteFigure far = new(Vector3.Zero, Width: 1f);
        DrawPart(near, z: -0.5f);
        DrawPart(near, z: 0.5f);
        DrawPart(near, z: 0f);
        DrawPart(far, z: 0.7f);
        DrawPart(far, z: -0.7f);

        Build();

        Assert.Equal([3, 4, 0, 1, 2], plan.SpriteOrder.ToArray());
        Assert.Equal(2, frame.DrawList.FigurePlaces.Length);
    }

    [Fact]
    public void ShapesAndGuisesOfPartsStayWithTheirFigure()
    {
        SpriteFigure near = new(new Vector3(0f, 0f, 0.1f), Width: 1f);
        Sprite partBehind = new(sheet) { Position = new Vector3(0f, 0f, -5f), PartOf = near };
        frame.Draw(new Silhouette(Core.Color.White), partBehind);
        frame.Draw(new Guise(GuiseForm.Hologram), partBehind);
        DrawSprite(sheet, z: 0f);

        Build();

        Assert.Equal([DrawKind.Sprite, DrawKind.Silhouette, DrawKind.Guise], GetKinds());
    }

    [Fact]
    public void AFrameWithoutFiguresRemembersNoPlaces()
    {
        DrawSprite(sheet);
        Assert.True(frame.DrawList.FigurePlaces.IsEmpty);

        DrawPart(new SpriteFigure(Vector3.One, Width: 1f), z: 0f);
        Assert.Equal([0, 1], frame.DrawList.Items.ToArray().Select(item => item.FigureNumber));

        frame.DrawList.Clear();
        Assert.True(frame.DrawList.FigurePlaces.IsEmpty);
    }

    private void DrawPart(SpriteFigure figure, float z)
    {
        frame.Draw(new Sprite(sheet) { Position = new Vector3(0f, 0f, z), PartOf = figure });
    }

    private static Bend CreateBend(int layer)
    {
        return new Bend(BendShape.Ring, Vector2.One) { Layer = layer };
    }

    private void DrawSprite(SpriteSheet spriteSheet, float z = 0f, int layer = 0, Glow glow = default)
    {
        frame.Draw(new Sprite(spriteSheet) { Position = new Vector3(0f, 0f, z), Layer = layer, Glow = glow });
    }

    private void Build(int? lastLayerWithEffects = null)
    {
        plan.Build(frame.DrawList, frame.CameraPose, lastLayerWithEffects);
    }

    private DrawKind[] GetKinds()
    {
        return [.. plan.Batches.ToArray().Select(batch => batch.Kind)];
    }
}
