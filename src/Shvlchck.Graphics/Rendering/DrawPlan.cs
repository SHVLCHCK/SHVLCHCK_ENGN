// 261227_code
// 261227_documentation
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Decides the order in which to draw a frame, and puts neighbors with the same texture together.</summary>
/// <remarks>
/// Layers go from low to high. In each layer, the solid meshes come first and fill the depth buffer. The sprites and
/// see-through meshes follow from back to front, and the depth buffer hides the parts that are behind a solid mesh.
/// </remarks>
internal sealed class DrawPlan
{
    private readonly RadixSorter sorter = new();
    private readonly List<SortEntry> entries = [];
    private readonly List<int> spriteOrder = [];
    private readonly List<DrawBatch> batches = [];
    private int firstBatchOfLayer;
    private int? firstBatchWithGlow;
    private int? firstBatchAboveEffects;

    /// <summary>The commands for the graphics card, in order.</summary>
    public ReadOnlySpan<DrawBatch> Batches => CollectionsMarshal.AsSpan(batches);

    /// <summary>The places of the sprites in the draw list, in the order in which they are drawn.</summary>
    public ReadOnlySpan<int> SpriteOrder => CollectionsMarshal.AsSpan(spriteOrder);

    /// <summary>How many of the commands clear the depth, which needs a new pass.</summary>
    public int DepthClearCount { get; private set; }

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
    public void Build(DrawList list, in CameraPose camera, int? lastLayerWithEffects = null)
    {
        entries.Clear();
        spriteOrder.Clear();
        batches.Clear();
        DepthClearCount = 0;
        HasHalo = false;
        firstBatchOfLayer = 0;
        firstBatchWithGlow = null;
        firstBatchAboveEffects = null;

        CreateEntries(list, camera);
        sorter.Sort(CollectionsMarshal.AsSpan(entries));
        CreateBatches(list, lastLayerWithEffects);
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
                _ => SortEntry.CreateSeeThroughKey(item.Layer, GetDistance(list.Sprites[item.Index], camera)),
            };

            entries.Add(new SortEntry(key, itemIndex));
        }
    }

    private static float GetDistance(in SpriteInstance sprite, in CameraPose camera)
    {
        return camera.GetSpriteDistance(sprite.Center, sprite.Facing);
    }

    private void CreateBatches(DrawList list, int? lastLayerWithEffects)
    {
        ReadOnlySpan<DrawItem> items = list.Items;
        ReadOnlySpan<Texture> spriteTextures = list.SpriteTextures;
        Texture? batchTexture = null;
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
            DepthClearCount += clearsDepth ? 1 : 0;
            bool isNewLayer = item.Layer != currentLayer;
            currentLayer = item.Layer;
            isDepthUsed = (isDepthUsed && !clearsDepth) || item.Kind == DrawKind.SolidMesh;

            if (item.Kind != DrawKind.Sprite)
            {
                batches.Add(new DrawBatch(item.Kind, item.Index, Count: 1, clearsDepth));
                batchTexture = null;
            }
            else
            {
                Texture texture = spriteTextures[item.Index];
                AddSprite(list, item.Index, startsBatch: texture != batchTexture || clearsDepth, clearsDepth);
                batchTexture = texture;
            }

            if (isNewLayer)
            {
                firstBatchOfLayer = batches.Count - 1;
            }

            if (lastLayerWithEffects is not null && item.Kind == DrawKind.Sprite)
            {
                RememberGlow(list, item.Index);
            }
        }
    }

    private void AddSprite(DrawList list, int spriteIndex, bool startsBatch, bool clearsDepth)
    {
        if (startsBatch)
        {
            batches.Add(new DrawBatch(DrawKind.Sprite, spriteOrder.Count, Count: 0, clearsDepth));
        }

        ref DrawBatch batch = ref CollectionsMarshal.AsSpan(batches)[^1];
        batch.Count++;
        spriteOrder.Add(spriteIndex);

        // Looking at every sprite in this order is slow, because they are all over the memory.
        if (list.HasUprightSprites)
        {
            batch.HasUprightSprites |= list.Sprites[spriteIndex].Facing == SpriteFacing.Upright;
        }
    }

    /// <summary>A sprite above the effects has its own colors anyway, so it does not count.</summary>
    private void RememberGlow(DrawList list, int spriteIndex)
    {
        if (list.Glows.IsEmpty || firstBatchAboveEffects is not null || list.Glows[spriteIndex] == default)
        {
            return;
        }

        firstBatchWithGlow ??= firstBatchOfLayer;
        HasHalo |= list.Glows[spriteIndex].Halo > 0f;
    }

    private void FindParts()
    {
        int endOfMainPart = firstBatchAboveEffects ?? batches.Count;
        MainPart = CreatePart(0, endOfMainPart);
        PartAboveEffects = CreatePart(endOfMainPart, batches.Count);
        PartWithGlow = CreatePart(firstBatchWithGlow ?? endOfMainPart, endOfMainPart);
    }

    private DrawPart CreatePart(int start, int end)
    {
        int depthClearCount = 0;

        foreach (DrawBatch batch in Batches[start..end])
        {
            depthClearCount += batch.ClearsDepth ? 1 : 0;
        }

        return new DrawPart(start, end - start, depthClearCount);
    }
}
