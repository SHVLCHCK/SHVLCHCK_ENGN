// 270102_code
// 270102_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Decides the order in which to draw a frame, and puts neighbors with the same texture and light together.</summary>
/// <remarks>
/// Layers go from low to high. In each layer, the solid meshes come first and fill the depth buffer. The sprites and
/// see-through meshes follow from back to front, and the depth buffer hides the parts that are behind a solid mesh. Water comes between
/// those that are behind its surface and those in front of it.
/// </remarks>
internal sealed class DrawPlan
{
    private readonly RadixSorter sorter = new();
    private readonly List<SortEntry> entries = [];
    private readonly List<int> spriteOrder = [];
    private readonly List<int> paintingOrder = [];
    private readonly List<int> patternOrder = [];
    private readonly List<int> freeSpriteOrder = [];
    private readonly List<int> reliefOrder = [];
    private readonly List<DrawBatch> batches = [];
    private Texture? reliefBatchTexture;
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

    /// <summary>The places of the free sprites in the draw list, in the order in which they are drawn.</summary>
    public ReadOnlySpan<int> FreeSpriteOrder => CollectionsMarshal.AsSpan(freeSpriteOrder);

    /// <summary>The places of the things with a raised edge in the draw list, in the order in which they are drawn.</summary>
    public ReadOnlySpan<int> ReliefOrder => CollectionsMarshal.AsSpan(reliefOrder);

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
        freeSpriteOrder.Clear();
        reliefOrder.Clear();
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
                DrawKind.SolidMesh or DrawKind.Foliage => SortEntry.CreateSolidKey(item.Layer),
                _ when item.SharedPlaceNumber > 0 && !item.IsBelowOthers => CreateKeyAt(list, item.Layer, list.SharedPlaces[item.SharedPlaceNumber - 1], camera),
                DrawKind.SeeThroughMesh or DrawKind.Painting when item.IsBelowOthers => SortEntry.CreateLowestKey(item.Layer),
                DrawKind.SeeThroughMesh or DrawKind.Glass => CreateMeshKey(list, list.Meshes[item.Index], camera),
                DrawKind.Water => SortEntry.CreateWaterKey(item.Layer),
                DrawKind.Falling => SortEntry.CreateFallingKey(item.Layer),
                DrawKind.Bend or DrawKind.Shimmer or DrawKind.SideWater => SortEntry.CreateBendKey(item.Layer),
                DrawKind.FlatThing => SortEntry.CreateSeeThroughKey(
                    item.Layer, camera.GetDistance(new Vector3(camera.Target.X, camera.Target.Y, list.Flat!.Things[item.Index].Depth))),
                DrawKind.Guise => CreateGuiseKey(list, list.Guises[item.Index], item, camera),
                DrawKind.Silhouette => CreateSilhouetteKey(list, list.Silhouettes[item.Index], item, camera),
                DrawKind.Painting => CreatePaintingKey(list, list.Paintings[item.Index], item.Layer, camera),
                DrawKind.LivingPicture => CreateLivingPictureKey(list, list.LivingPictures[item.Index], camera),
                DrawKind.DeepPicture => CreateKeyAt(list, item.Layer, list.DeepPictures[item.Index].Position, camera),
                DrawKind.Pattern => CreatePatternKey(list, list.Patterns[item.Index], item.Layer, camera),
                DrawKind.FreeSprite => CreateKeyAt(list, item.Layer, list.FreeSprites[item.Index].Center, camera),
                DrawKind.Relief => CreateKeyAt(list, item.Layer, list.Reliefs[item.Index].Center, camera),
                _ => CreateSpriteKey(list, list.Sprites[item.Index], item, camera),
            };

            entries.Add(new SortEntry(key, itemIndex));
        }
    }

    /// <summary>Gives the place of a see-through thing in the order. Water covers it when it is on the other side of the surface.</summary>
    /// <param name="list">What has the waters.</param>
    /// <param name="layer">The layer of the thing.</param>
    /// <param name="center">Where the thing is.</param>
    /// <param name="distance">How far away it counts.</param>
    /// <param name="camera">The camera.</param>
    private static ulong CreateSeeThroughKey(DrawList list, int layer, Vector3 center, float distance, in CameraPose camera)
    {
        bool isAfterWater = !list.Waters.IsEmpty && camera.Eye is Vector3 eye && !WaterFinder.IsBehindWater(list.Waters, eye, center, layer);
        return isAfterWater ? SortEntry.CreateKeyAfterWater(layer, distance) : SortEntry.CreateSeeThroughKey(layer, distance);
    }

    private static ulong CreateKeyAt(DrawList list, int layer, Vector3 center, in CameraPose camera)
    {
        return CreateSeeThroughKey(list, layer, center, camera.GetDistance(center), camera);
    }

    private static ulong CreateMeshKey(DrawList list, in MeshInstance mesh, in CameraPose camera)
    {
        return CreateSeeThroughKey(list, mesh.Layer, mesh.Position, camera.GetDistance(mesh.Position), camera);
    }

    /// <summary>All parts of a figure get the same key, from the place where it stands. Things with the same key keep their order.</summary>
    private static ulong CreateSpriteKey(DrawList list, in SpriteInstance sprite, in DrawItem item, in CameraPose camera)
    {
        Vector3 place = item.FigureNumber > 0 ? list.FigurePlaces[item.FigureNumber - 1] : sprite.Center;
        return CreateSeeThroughKey(list, item.Layer, place, camera.GetSpriteDistance(place, sprite.Facing), camera);
    }

    private static ulong CreatePaintingKey(DrawList list, in PaintingInstance painting, int layer, in CameraPose camera)
    {
        return CreateSeeThroughKey(list, layer, painting.Center, camera.GetDistance(painting.Center), camera);
    }

    private static ulong CreateLivingPictureKey(DrawList list, in LivingPicture picture, in CameraPose camera)
    {
        return CreateSeeThroughKey(list, picture.Layer, picture.Position, camera.GetDistance(picture.Position), camera);
    }

    /// <summary>A figure in a shield is behind its front, so a ball counts as near as its nearest place.</summary>
    private static ulong CreatePatternKey(DrawList list, in PatternInstance pattern, int layer, in CameraPose camera)
    {
        float distance = camera.GetDistance(pattern.Center);
        float nearest = pattern.IsBall && camera.Eye is not null ? MathF.Max(distance - pattern.Surroundings.X, 0f) : distance;
        return CreateSeeThroughKey(list, layer, pattern.Center, nearest, camera);
    }

    /// <summary>What shows through walls comes last, because everything else on the layer would cover it.</summary>
    private static ulong CreateSilhouetteKey(DrawList list, in SilhouetteInstance silhouette, in DrawItem item, in CameraPose camera)
    {
        if (silhouette.ShowsOnlyWhatIsHidden)
        {
            return SortEntry.CreateBendKey(silhouette.Layer);
        }

        return silhouette.IsMesh
            ? CreateMeshKey(list, silhouette.Mesh, camera)
            : CreateSpriteKey(list, silhouette.Sprite, item, camera);
    }

    private static ulong CreateGuiseKey(DrawList list, in GuiseInstance guise, in DrawItem item, in CameraPose camera)
    {
        if (guise.IsSolid)
        {
            return SortEntry.CreateSolidKey(guise.Layer);
        }

        return guise.IsMesh ? CreateMeshKey(list, guise.Mesh, camera) : CreateSpriteKey(list, guise.Sprite, item, camera);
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
            isDepthUsed = (isDepthUsed && !clearsDepth) || item.Kind is DrawKind.SolidMesh or DrawKind.Water or DrawKind.Glass or DrawKind.Foliage
                || (item.Kind == DrawKind.Guise && list.Guises[item.Index].IsSolid);

            if (item.Kind is DrawKind.Bend or DrawKind.Shimmer)
            {
                bool isFirstBend = isNewLayer || batches.Count == 0 || batches[^1].Kind is not (DrawKind.Bend or DrawKind.Shimmer);
                batches.Add(new DrawBatch(item.Kind, item.Index, Count: 1, clearsDepth) { NeedsPictureBehind = isFirstBend });
                batchTexture = null;
            }
            else if (item.Kind == DrawKind.Water)
            {
                bool isFirstWater = isNewLayer || batches.Count == 0 || batches[^1].Kind != DrawKind.Water;
                batches.Add(new DrawBatch(item.Kind, item.Index, Count: 1, clearsDepth) { NeedsPictureBehind = isFirstWater });
                batchTexture = null;
            }
            else if (item.Kind is DrawKind.Glass or DrawKind.SideWater)
            {
                // The next pane or water shows this one too, so each of them needs the picture again.
                batches.Add(new DrawBatch(item.Kind, item.Index, Count: 1, clearsDepth) { NeedsPictureBehind = true });
                batchTexture = null;
            }
            else if (item.Kind is DrawKind.Painting or DrawKind.Pattern)
            {
                AddPainting(item, item.Kind == DrawKind.Painting ? paintingOrder : patternOrder, clearsDepth);
                batchTexture = null;
            }
            else if (item.Kind == DrawKind.FreeSprite)
            {
                AddFreeSprite(list, item.Index, clearsDepth);
                batchTexture = null;
            }
            else if (item.Kind == DrawKind.Relief)
            {
                AddRelief(list, item.Index, clearsDepth);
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
    private void AddFreeSprite(DrawList list, int index, bool clearsDepth)
    {
        bool goesOn = !clearsDepth && GoesOn(DrawKind.FreeSprite) && list.FreeSpriteTextures[index] == list.FreeSpriteTextures[freeSpriteOrder[^1]];

        if (!goesOn)
        {
            batches.Add(new DrawBatch(DrawKind.FreeSprite, freeSpriteOrder.Count, Count: 0, clearsDepth));
        }

        CollectionsMarshal.AsSpan(batches)[^1].Count++;
        freeSpriteOrder.Add(index);
    }

    /// <summary>Only things with the shape of a sign need their texture, so all others go along with them.</summary>
    private void AddRelief(DrawList list, int index, bool clearsDepth)
    {
        Texture? texture = list.ReliefTextures[index];
        bool goesOn = !clearsDepth && GoesOn(DrawKind.Relief) && (texture is null || reliefBatchTexture is null || texture == reliefBatchTexture);

        if (!goesOn)
        {
            batches.Add(new DrawBatch(DrawKind.Relief, reliefOrder.Count, Count: 0, clearsDepth));
            reliefBatchTexture = null;
        }

        reliefBatchTexture ??= texture;
        CollectionsMarshal.AsSpan(batches)[^1].Count++;
        reliefOrder.Add(index);
    }

    /// <summary>Whether the last command draws the same kind on the same picture.</summary>
    private bool GoesOn(DrawKind kind)
    {
        return batches.Count > (firstBatchAboveEffects ?? 0) && batches[^1].Kind == kind;
    }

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
        if (item.Kind is DrawKind.Bend or DrawKind.Shimmer or DrawKind.Water or DrawKind.Glass or DrawKind.Foliage or DrawKind.Falling
            or DrawKind.SideWater)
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
        else if (item.Kind == DrawKind.LivingPicture)
        {
            ref readonly LivingPicture picture = ref list.LivingPictures[item.Index];
            RememberPaintedGlow(picture.Brightness, picture.Halo);
        }
        else if (item.Kind == DrawKind.DeepPicture)
        {
            ref readonly DeepPicture picture = ref list.DeepPictures[item.Index];
            RememberPaintedGlow(picture.Look?.Lights is { Count: > 0 } ? picture.Brightness : 0f, picture.Halo);
        }
        else if (item.Kind == DrawKind.FreeSprite)
        {
            Glow glow = list.FreeSprites[item.Index].Glow;
            RememberPaintedGlow(MathF.Max(glow.Brightness, glow.Halo), glow.Halo);
        }
        else if (item.Kind == DrawKind.Relief)
        {
            ref readonly ReliefInstance relief = ref list.Reliefs[item.Index];
            RememberPaintedGlow(relief.Shines ? 1f : 0f, relief.Shine.W);
        }
        else if (item.Kind == DrawKind.FlatThing)
        {
            FlatThing thing = list.Flat!.Things[item.Index];
            RememberPaintedGlow(thing.Shines ? 1f : 0f, thing.HasHalo ? 1f : 0f);
        }
        else if (item.Kind == DrawKind.Sprite)
        {
            if (!list.Glows.IsEmpty && list.Glows[item.Index] != default)
            {
                firstBatchWithGlow ??= firstBatchOfLayer;
                HasHalo |= list.Glows[item.Index].Halo > 0f;
            }
        }
        else if (glowSearch == GlowSearch.SpritesAndMeshes && ShinesAsMesh(list, item.Index))
        {
            firstBatchWithGlow ??= firstBatchOfLayer;
        }
    }

    private static bool ShinesAsMesh(DrawList list, int index)
    {
        return list.Meshes[index].OwnLight > 0f || (!list.Materials.IsEmpty && list.Materials[index].Shines);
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
