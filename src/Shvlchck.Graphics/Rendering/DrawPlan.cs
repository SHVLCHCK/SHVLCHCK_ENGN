// 261229_code
// 261229_documentation
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Decides the order in which to draw a frame, and puts neighbors with the same texture and light together.</summary>
/// <remarks>
/// Layers go from low to high. In each layer, the solid meshes come first and fill the depth buffer. The sprites and
/// see-through meshes follow from back to front, and the depth buffer hides the parts that are behind a solid mesh.
/// </remarks>
internal sealed class DrawPlan
{
    private readonly RadixSorter sorter = new();
    private readonly List<SortEntry> entries = [];
    private readonly List<int> spriteOrder = [];
    private readonly List<int> paintingOrder = [];
    private readonly List<int> patternOrder = [];
    private readonly List<DrawBatch> batches = [];
    private int firstBatchOfLayer;
    private int? firstBatchWithGlow;
    private int? firstBatchAboveEffects;

    /// <summary>The commands for the graphics card, in order.</summary>
    public ReadOnlySpan<DrawBatch> Batches => CollectionsMarshal.AsSpan(batches);

    /// <summary>The places of the sprites in the draw list, in the order in which they are drawn.</summary>
    public ReadOnlySpan<int> SpriteOrder => CollectionsMarshal.AsSpan(spriteOrder);

    /// <summary>The places of the paintings in the draw list, in the order in which they are drawn.</summary>
    public ReadOnlySpan<int> PaintingOrder => CollectionsMarshal.AsSpan(paintingOrder);

    /// <summary>The places of the patterns in the draw list, in the order in which they are drawn.</summary>
    public ReadOnlySpan<int> PatternOrder => CollectionsMarshal.AsSpan(patternOrder);

    /// <summary>The commands below the layers that stay out of the effects. That is all of them on a frame without such layers.</summary>
    public DrawPart MainPart { get; private set; }

    /// <summary>The commands for the layers that stay out of the effects.</summary>
    public DrawPart PartAboveEffects { get; private set; }

    /// <summary>
    /// The end of <see cref="MainPart"/>, from the lowest layer on which something shines by itself. What is below cannot cover it.
    /// </summary>
    public DrawPart PartWithGlow { get; private set; }

    /// <summary>True when something in <see cref="PartWithGlow"/> has a halo.</summary>
    public bool HasHalo { get; private set; }

    /// <summary>Replaces the plan with one for this frame.</summary>
    /// <param name="list">What to draw.</param>
    /// <param name="camera">The camera, which decides what is behind what.</param>
    /// <param name="lastLayerWithEffects">The highest layer that the effects change, or null when there are no effects.</param>
    /// <param name="glowSearch">What can shine by itself. Without effects, nothing can.</param>
    public void Build(DrawList list, in CameraPose camera, int? lastLayerWithEffects = null, GlowSearch glowSearch = GlowSearch.Sprites)
    {
        entries.Clear();
        spriteOrder.Clear();
        paintingOrder.Clear();
        patternOrder.Clear();
        batches.Clear();
        HasHalo = false;
        firstBatchOfLayer = 0;
        firstBatchWithGlow = null;
        firstBatchAboveEffects = null;

        CreateEntries(list, camera);
        sorter.Sort(CollectionsMarshal.AsSpan(entries));
        CreateBatches(list, lastLayerWithEffects, lastLayerWithEffects is null ? GlowSearch.None : glowSearch);
        FindParts();
    }

    private void CreateEntries(DrawList list, in CameraPose camera)
    {
        ReadOnlySpan<DrawItem> items = list.Items;

        for (int itemIndex = 0; itemIndex < items.Length; itemIndex++)
        {
            DrawItem item = items[itemIndex];

            ulong key = item.Kind switch
            {
                DrawKind.SolidMesh => SortEntry.CreateSolidKey(item.Layer),
                DrawKind.SeeThroughMesh => SortEntry.CreateSeeThroughKey(
                    item.Layer, camera.GetDistance(list.Meshes[item.Index].Position)),
                DrawKind.Bend or DrawKind.Shimmer => SortEntry.CreateBendKey(item.Layer),
                DrawKind.Guise => CreateGuiseKey(list.Guises[item.Index], camera),
                DrawKind.Silhouette => CreateSilhouetteKey(list.Silhouettes[item.Index], camera),
                DrawKind.Painting => SortEntry.CreateSeeThroughKey(item.Layer, camera.GetDistance(list.Paintings[item.Index].Center)),
                DrawKind.Pattern => SortEntry.CreateSeeThroughKey(item.Layer, FindPatternDistance(list.Patterns[item.Index], camera)),
                _ => SortEntry.CreateSeeThroughKey(item.Layer, GetDistance(list.Sprites[item.Index], camera)),
            };

            entries.Add(new SortEntry(key, itemIndex));
        }
    }

    /// <summary>A figure in a shield is behind its front, so a ball counts as near as its nearest place.</summary>
    private static float FindPatternDistance(in PatternInstance pattern, in CameraPose camera)
    {
        float distance = camera.GetDistance(pattern.Center);
        return pattern.IsBall && camera.Eye is not null ? MathF.Max(distance - pattern.Surroundings.X, 0f) : distance;
    }

    /// <summary>What shows through walls comes last, because everything else on the layer would cover it.</summary>
    private static ulong CreateSilhouetteKey(in SilhouetteInstance silhouette, in CameraPose camera)
    {
        if (silhouette.ShowsOnlyWhatIsHidden)
        {
            return SortEntry.CreateBendKey(silhouette.Layer);
        }

        float distance = silhouette.IsMesh ? camera.GetDistance(silhouette.Mesh.Position) : GetDistance(silhouette.Sprite, camera);
        return SortEntry.CreateSeeThroughKey(silhouette.Layer, distance);
    }

    private static ulong CreateGuiseKey(in GuiseInstance guise, in CameraPose camera)
    {
        if (guise.IsSolid)
        {
            return SortEntry.CreateSolidKey(guise.Layer);
        }

        float distance = guise.IsMesh ? camera.GetDistance(guise.Mesh.Position) : GetDistance(guise.Sprite, camera);
        return SortEntry.CreateSeeThroughKey(guise.Layer, distance);
    }

    private static float GetDistance(in SpriteInstance sprite, in CameraPose camera)
    {
        return camera.GetSpriteDistance(sprite.Center, sprite.Facing);
    }

    private void CreateBatches(DrawList list, int? lastLayerWithEffects, GlowSearch glowSearch)
    {
        ReadOnlySpan<DrawItem> items = list.Items;
        ReadOnlySpan<Texture> spriteTextures = list.SpriteTextures;
        Texture? batchTexture = null;
        bool isBatchLit = false;
        int currentLayer = int.MinValue;
        bool isDepthUsed = false;

        foreach (SortEntry entry in CollectionsMarshal.AsSpan(entries))
        {
            DrawItem item = items[entry.ItemIndex];

            // The layers above the effects are drawn on another picture, which starts without any depth.
            if (firstBatchAboveEffects is null && item.Layer > lastLayerWithEffects)
            {
                firstBatchAboveEffects = batches.Count;
                isDepthUsed = false;
                batchTexture = null;
            }

            // Without this, a solid mesh would also hide parts of the layers above it.
            bool clearsDepth = isDepthUsed && item.Layer != currentLayer;
            bool isNewLayer = item.Layer != currentLayer;
            currentLayer = item.Layer;
            isDepthUsed = (isDepthUsed && !clearsDepth) || item.Kind == DrawKind.SolidMesh
                || (item.Kind == DrawKind.Guise && list.Guises[item.Index].IsSolid);

            if (item.Kind is DrawKind.Bend or DrawKind.Shimmer)
            {
                bool isFirstBend = isNewLayer || batches.Count == 0 || batches[^1].Kind is not (DrawKind.Bend or DrawKind.Shimmer);
                batches.Add(new DrawBatch(item.Kind, item.Index, Count: 1, clearsDepth) { NeedsPictureBehind = isFirstBend });
                batchTexture = null;
            }
            else if (item.Kind is DrawKind.Painting or DrawKind.Pattern)
            {
                AddPainting(item, item.Kind == DrawKind.Painting ? paintingOrder : patternOrder, clearsDepth);
                batchTexture = null;
            }
            else if (item.Kind != DrawKind.Sprite)
            {
                batches.Add(new DrawBatch(item.Kind, item.Index, Count: 1, clearsDepth));
                batchTexture = null;
            }
            else
            {
                Texture texture = spriteTextures[item.Index];
                bool startsBatch = texture != batchTexture || item.IsLit != isBatchLit || clearsDepth;
                AddSprite(list, item, startsBatch, clearsDepth);
                batchTexture = texture;
                isBatchLit = item.IsLit;
            }

            if (isNewLayer)
            {
                firstBatchOfLayer = batches.Count - 1;
            }

            if (glowSearch != GlowSearch.None && firstBatchAboveEffects is null)
            {
                RememberGlow(list, item, glowSearch);
            }
        }
    }

    private void AddSprite(DrawList list, in DrawItem item, bool startsBatch, bool clearsDepth)
    {
        if (startsBatch)
        {
            batches.Add(new DrawBatch(DrawKind.Sprite, spriteOrder.Count, Count: 0, clearsDepth) { IsLit = item.IsLit });
        }

        ref DrawBatch batch = ref CollectionsMarshal.AsSpan(batches)[^1];
        batch.Count++;
        spriteOrder.Add(item.Index);

        // Looking at every sprite in this order is slow, because they are all over the memory.
        if (list.HasUprightSprites)
        {
            batch.HasUprightSprites |= list.Sprites[item.Index].Facing == SpriteFacing.Upright;
        }
    }

    /// <summary>Paintings and patterns need no textures, so all neighbors with the same light go together.</summary>
    private void AddPainting(in DrawItem item, List<int> order, bool clearsDepth)
    {
        bool goesOn = !clearsDepth && batches.Count > (firstBatchAboveEffects ?? 0)
            && batches[^1].Kind == item.Kind && batches[^1].IsLit == item.IsLit && batches[^1].IsOnSurface == item.IsOnSurface;

        if (!goesOn)
        {
            batches.Add(new DrawBatch(item.Kind, order.Count, Count: 0, clearsDepth)
            {
                IsLit = item.IsLit,
                IsOnSurface = item.IsOnSurface,
            });
        }

        CollectionsMarshal.AsSpan(batches)[^1].Count++;
        order.Add(item.Index);
    }

    private void RememberGlow(DrawList list, in DrawItem item, GlowSearch glowSearch)
    {
        if (item.Kind is DrawKind.Bend or DrawKind.Shimmer)
        {
            return;
        }

        if (item.Kind == DrawKind.Silhouette)
        {
            firstBatchWithGlow ??= firstBatchOfLayer;
        }
        else if (item.Kind == DrawKind.Guise)
        {
            ref readonly GuiseInstance guise = ref list.Guises[item.Index];
            firstBatchWithGlow ??= firstBatchOfLayer;
            HasHalo |= guise.Glow.Halo > 0f || (guise.Look.Halo > 0f && guise.Look.Heat > 0f);
        }
        else if (item.Kind == DrawKind.Painting)
        {
            ref readonly PaintingInstance painting = ref list.Paintings[item.Index];
            RememberPaintedGlow(painting.Heat, painting.Halo);
        }
        else if (item.Kind == DrawKind.Pattern)
        {
            ref readonly PatternInstance pattern = ref list.Patterns[item.Index];
            RememberPaintedGlow(pattern.Heat, pattern.Halo);
        }
        else if (item.Kind == DrawKind.Sprite)
        {
            if (!list.Glows.IsEmpty && list.Glows[item.Index] != default)
            {
                firstBatchWithGlow ??= firstBatchOfLayer;
                HasHalo |= list.Glows[item.Index].Halo > 0f;
            }
        }
        else if (glowSearch == GlowSearch.SpritesAndMeshes && list.Meshes[item.Index].OwnLight > 0f)
        {
            firstBatchWithGlow ??= firstBatchOfLayer;
        }
    }

    private void RememberPaintedGlow(float heat, float halo)
    {
        if (heat > 0f)
        {
            firstBatchWithGlow ??= firstBatchOfLayer;
            HasHalo |= halo > 0f;
        }
    }

    private void FindParts()
    {
        int endOfMainPart = firstBatchAboveEffects ?? batches.Count;
        MainPart = CreatePart(0, endOfMainPart);
        PartAboveEffects = CreatePart(endOfMainPart, batches.Count);
        PartWithGlow = CreatePart(firstBatchWithGlow ?? endOfMainPart, endOfMainPart);
    }

    private static DrawPart CreatePart(int start, int end)
    {
        return new DrawPart(start, end - start);
    }
}
