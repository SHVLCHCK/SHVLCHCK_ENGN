// 270102_code
// 270102_documentation
using System.Numerics;
using System.Runtime.InteropServices;

namespace Shvlchck.Graphics.Rendering;

/// <summary>Everything that the game asked to draw on one frame, in the order in which it asked.</summary>
/// <remarks>The lists keep their memory between frames, so drawing makes no garbage once they are large enough.</remarks>
internal sealed class DrawList
{
    private readonly List<DrawItem> items = [];
    private readonly List<SpriteInstance> sprites = [];
    private readonly List<Texture> spriteTextures = [];
    private readonly List<MeshInstance> meshes = [];
    private readonly List<Lamp> lamps = [];
    private readonly List<Bend> bends = [];
    private readonly List<PaintingInstance> paintings = [];
    private readonly List<SilhouetteInstance> silhouettes = [];
    private readonly List<PatternInstance> patterns = [];
    private readonly List<GuiseInstance> guises = [];
    private readonly List<WaterInstance> waters = [];
    private readonly List<LivingPicture> livingPictures = [];
    private readonly List<DeepPicture> deepPictures = [];
    private readonly List<FreeSpriteInstance> freeSprites = [];
    private readonly List<Texture> freeSpriteTextures = [];
    private readonly List<ReliefInstance> reliefs = [];
    private readonly List<Texture?> reliefTextures = [];

    /// <summary>Stays empty until a game draws things that belong together, such as the parts of a card.</summary>
    private readonly List<Vector3> sharedPlaces = [];

    /// <summary>The number of the place that everything shares which is added now, counted from 1, or 0 for none.</summary>
    private int sharedPlaceNumber;

    /// <summary>Stays empty until a sprite is a part of a figure, so that other games do not fill it.</summary>
    private readonly List<Vector3> figurePlaces = [];

    /// <summary>Is there only from the first thing in it, so that other games do not have it.</summary>
    private FoliageList? foliage;

    /// <summary>Is there only from the first thing in it, so that other games do not have it.</summary>
    private FlatList? flat;

    /// <summary>Stays empty until a mesh has a material, so that other games do not fill it.</summary>
    private readonly List<MaterialUniforms> materials = [];

    /// <summary>Stays empty until something shines, so that other games do not fill it.</summary>
    private readonly List<Glow> glows = [];

    public ReadOnlySpan<DrawItem> Items => CollectionsMarshal.AsSpan(items);

    public ReadOnlySpan<SpriteInstance> Sprites => CollectionsMarshal.AsSpan(sprites);

    /// <summary>The texture of each sprite in <see cref="Sprites"/>.</summary>
    public ReadOnlySpan<Texture> SpriteTextures => CollectionsMarshal.AsSpan(spriteTextures);

    public ReadOnlySpan<MeshInstance> Meshes => CollectionsMarshal.AsSpan(meshes);

    public ReadOnlySpan<Lamp> Lamps => CollectionsMarshal.AsSpan(lamps);

    public ReadOnlySpan<Bend> Bends => CollectionsMarshal.AsSpan(bends);

    public ReadOnlySpan<PaintingInstance> Paintings => CollectionsMarshal.AsSpan(paintings);

    public ReadOnlySpan<SilhouetteInstance> Silhouettes => CollectionsMarshal.AsSpan(silhouettes);

    public ReadOnlySpan<PatternInstance> Patterns => CollectionsMarshal.AsSpan(patterns);

    public ReadOnlySpan<GuiseInstance> Guises => CollectionsMarshal.AsSpan(guises);

    public ReadOnlySpan<WaterInstance> Waters => CollectionsMarshal.AsSpan(waters);

    public ReadOnlySpan<LivingPicture> LivingPictures => CollectionsMarshal.AsSpan(livingPictures);

    public ReadOnlySpan<DeepPicture> DeepPictures => CollectionsMarshal.AsSpan(deepPictures);

    public ReadOnlySpan<FreeSpriteInstance> FreeSprites => CollectionsMarshal.AsSpan(freeSprites);

    /// <summary>The texture of each sprite in <see cref="FreeSprites"/>.</summary>
    public ReadOnlySpan<Texture> FreeSpriteTextures => CollectionsMarshal.AsSpan(freeSpriteTextures);

    public ReadOnlySpan<ReliefInstance> Reliefs => CollectionsMarshal.AsSpan(reliefs);

    /// <summary>The texture with the sign of each thing in <see cref="Reliefs"/>, or null for a thing with another shape.</summary>
    public ReadOnlySpan<Texture?> ReliefTextures => CollectionsMarshal.AsSpan(reliefTextures);

    /// <summary>Places that several things share, so that they are drawn one after the other.</summary>
    public ReadOnlySpan<Vector3> SharedPlaces => CollectionsMarshal.AsSpan(sharedPlaces);

    /// <summary>Whether things that belong together are added now.</summary>
    public bool IsTogether => sharedPlaceNumber > 0;

    /// <summary>Where the figures stand whose parts are in the list. Parts that follow each other share a place.</summary>
    public ReadOnlySpan<Vector3> FigurePlaces => CollectionsMarshal.AsSpan(figurePlaces);

    /// <summary>The copied meshes, meadows and flags, or null when there never were any.</summary>
    public FoliageList? Foliage => foliage;

    /// <summary>True when there are copied meshes, meadows or flags on this frame.</summary>
    public bool HasFoliage => foliage is not null && !foliage.Items.IsEmpty;

    /// <summary>What only a flat view shows, or null when there never was any.</summary>
    public FlatList? Flat => flat;

    /// <summary>True when there is something on this frame that only a flat view shows.</summary>
    public bool HasFlatThings => flat is not null && !flat.Things.IsEmpty;

    /// <summary>How each sprite in <see cref="Sprites"/> shines by itself, or nothing when none of them does.</summary>
    public ReadOnlySpan<Glow> Glows => CollectionsMarshal.AsSpan(glows);

    /// <summary>What each mesh in <see cref="Meshes"/> is made of, or nothing when none of them has a material.</summary>
    public ReadOnlySpan<MaterialUniforms> Materials => CollectionsMarshal.AsSpan(materials);

    /// <summary>True when at least one mesh is glass, for which somebody has to find the distances.</summary>
    public bool HasGlass { get; private set; }

    /// <summary>True when something bends the picture behind it. Water does that by itself.</summary>
    public bool BendsPicture { get; private set; }

    /// <summary>The weather, or null when the frame has none.</summary>
    public WeatherPose? Weather { get; private set; }

    /// <summary>What remembers who went over the ground, or null when the frame has none.</summary>
    public GroundMemory? Memory { get; set; }

    /// <summary>True when at least one mesh is ground that can show marks.</summary>
    public bool HasGroundWithMarks { get; private set; }

    /// <summary>True when at least one sprite is upright. Without any, nobody has to look for them.</summary>
    public bool HasUprightSprites { get; private set; }

    /// <summary>True when at least one sprite takes the light of the world.</summary>
    public bool HasLitSprites { get; private set; }

    /// <summary>True when at least one painting takes the light of the world.</summary>
    public bool HasLitPaintings { get; private set; }

    /// <summary>
    /// True when at least one painting or pattern changes where it meets something solid, for which somebody has to find the distances.
    /// </summary>
    public bool HasSoftPaintings { get; private set; }

    public void Add(in SpriteInstance sprite, Texture texture, int layer, Glow glow = default, bool isLit = false, SpriteFigure? figure = null)
    {
        AddGlow(glow);
        HasUprightSprites |= sprite.Facing == SpriteFacing.Upright;
        HasLitSprites |= isLit;
        items.Add(new DrawItem(DrawKind.Sprite, sprites.Count, layer, isLit) { FigureNumber = FindNumber(figure), SharedPlaceNumber = sharedPlaceNumber });
        sprites.Add(sprite);
        spriteTextures.Add(texture);
    }

    public void Add(in MeshInstance mesh)
    {
        AddMaterial(mesh);
        bool isGlass = mesh.Material is not null && materials[^1].IsGlass;
        bool isSeeThrough = mesh.Mesh.IsSeeThrough || mesh.Texture.IsSeeThrough || mesh.Tint.Alpha < 1f;
        DrawKind kind = isGlass ? DrawKind.Glass : isSeeThrough ? DrawKind.SeeThroughMesh : DrawKind.SolidMesh;
        HasGlass |= isGlass;
        HasGroundWithMarks |= mesh.Marks != GroundMarks.None;
        items.Add(new DrawItem(kind, meshes.Count, mesh.Layer) { IsBelowOthers = mesh.IsBelowOthers });
        meshes.Add(mesh);
    }

    public void Add(in Lamp lamp)
    {
        lamps.Add(lamp);
    }

    public void Add(in Bend bend)
    {
        items.Add(new DrawItem(DrawKind.Bend, bends.Count, bend.Layer));
        bends.Add(bend);
        BendsPicture = true;
    }

    public void Add(in PaintingInstance painting, int layer, bool isLit, bool isOnSurface = false, bool isBelowOthers = false)
    {
        HasLitPaintings |= isLit;
        HasSoftPaintings |= painting.IsSoft;
        items.Add(new DrawItem(DrawKind.Painting, paintings.Count, layer, isLit, isOnSurface) { IsBelowOthers = isBelowOthers, SharedPlaceNumber = sharedPlaceNumber });
        paintings.Add(painting);
    }

    public void Add(in SilhouetteInstance silhouette, SpriteFigure? figure = null)
    {
        items.Add(new DrawItem(DrawKind.Silhouette, silhouettes.Count, silhouette.Layer) { FigureNumber = FindNumber(figure) });
        silhouettes.Add(silhouette);
    }

    /// <param name="pattern">The pattern.</param>
    /// <param name="layer">Its draw layer.</param>
    /// <param name="isInSpace">Whether the camera has a perspective view. Only then there are distances.</param>
    public void Add(in PatternInstance pattern, int layer, bool isInSpace)
    {
        HasSoftPaintings |= isInSpace && pattern.NeedsDistances;
        items.Add(new DrawItem(DrawKind.Pattern, patterns.Count, layer, IsOnSurface: isInSpace && pattern.IsBall) { SharedPlaceNumber = sharedPlaceNumber });
        patterns.Add(pattern);
    }

    public void Add(in GuiseInstance guise, SpriteFigure? figure = null)
    {
        BendsPicture |= guise.IsShimmer;
        DrawKind kind = guise.IsShimmer ? DrawKind.Shimmer : DrawKind.Guise;
        items.Add(new DrawItem(kind, guises.Count, guise.Layer) { FigureNumber = FindNumber(figure) });
        guises.Add(guise);
    }

    public void Add(in WaterInstance water)
    {
        items.Add(new DrawItem(DrawKind.Water, waters.Count, water.Layer));
        waters.Add(water);
    }

    public void Add(in LivingPicture picture)
    {
        items.Add(new DrawItem(DrawKind.LivingPicture, livingPictures.Count, picture.Layer) { SharedPlaceNumber = sharedPlaceNumber });
        livingPictures.Add(picture);
    }

    public void Add(in DeepPicture picture)
    {
        items.Add(new DrawItem(DrawKind.DeepPicture, deepPictures.Count, picture.Layer) { SharedPlaceNumber = sharedPlaceNumber });
        deepPictures.Add(picture);
    }

    public void Add(in FreeSpriteInstance sprite, Texture texture, int layer)
    {
        items.Add(new DrawItem(DrawKind.FreeSprite, freeSprites.Count, layer) { SharedPlaceNumber = sharedPlaceNumber });
        freeSprites.Add(sprite);
        freeSpriteTextures.Add(texture);
    }

    public void Add(in ReliefInstance relief, Texture? texture, int layer)
    {
        items.Add(new DrawItem(DrawKind.Relief, reliefs.Count, layer) { SharedPlaceNumber = sharedPlaceNumber });
        reliefs.Add(relief);
        reliefTextures.Add(texture);
    }

    /// <summary>Lets everything that is added from now on share a place, until <see cref="EndTogether"/>.</summary>
    public void BeginTogether(Vector3 place)
    {
        sharedPlaces.Add(place);
        sharedPlaceNumber = sharedPlaces.Count;
    }

    public void EndTogether()
    {
        sharedPlaceNumber = 0;
    }

    public void Add(in CopiedMesh mesh, in WindPose wind)
    {
        AddFoliage(mesh.Layer).Add(mesh, wind);
    }

    public void Add(in Grass grass, in WindPose wind, ReadOnlySpan<GrassPush> pushes)
    {
        AddFoliage(grass.Layer).Add(grass, wind, pushes);
    }

    public void Add(in Flag flag, in WindPose wind)
    {
        AddFoliage(flag.Layer).Add(flag, wind);
    }

    /// <summary>Gives the list for things that only a flat view shows. They come in the order at the place where they are added.</summary>
    /// <param name="bendsPicture">Whether water comes, which reads the picture behind it.</param>
    public FlatList GetFlat(bool bendsPicture = false)
    {
        BendsPicture |= bendsPicture;
        return flat ??= new FlatList(items);
    }

    /// <summary>Uses a weather in place of the one before. Only what falls in it is a thing to draw.</summary>
    public void Use(in WeatherPose weather)
    {
        if (Weather is not null)
        {
            items.RemoveAll(static item => item.Kind == DrawKind.Falling);
        }

        Weather = weather;

        if (weather.Count > 0)
        {
            items.Add(new DrawItem(DrawKind.Falling, 0, weather.Layer));
        }
    }

    /// <summary>Whether something in the list shows a texture.</summary>
    public bool Uses(Texture texture)
    {
        foreach (Texture used in SpriteTextures)
        {
            if (used == texture)
            {
                return true;
            }
        }

        foreach (ref readonly MeshInstance mesh in Meshes)
        {
            if (mesh.Texture == texture)
            {
                return true;
            }
        }

        foreach (ref readonly SilhouetteInstance silhouette in Silhouettes)
        {
            if (silhouette.Texture == texture)
            {
                return true;
            }
        }

        foreach (ref readonly GuiseInstance guise in Guises)
        {
            if (guise.Texture == texture)
            {
                return true;
            }
        }

        foreach (ref readonly LivingPicture picture in LivingPictures)
        {
            if (picture.Texture == texture)
            {
                return true;
            }
        }

        foreach (ref readonly DeepPicture picture in DeepPictures)
        {
            if (picture.Texture == texture || picture.Guide == texture)
            {
                return true;
            }
        }

        if (freeSpriteTextures.Contains(texture) || reliefTextures.Contains(texture))
        {
            return true;
        }

        return foliage?.Uses(texture) == true || flat?.Uses(texture) == true;
    }

    public void Clear()
    {
        items.Clear();
        sprites.Clear();
        spriteTextures.Clear();
        meshes.Clear();
        lamps.Clear();
        bends.Clear();
        paintings.Clear();
        silhouettes.Clear();
        patterns.Clear();
        guises.Clear();
        waters.Clear();
        livingPictures.Clear();
        deepPictures.Clear();
        freeSprites.Clear();
        freeSpriteTextures.Clear();
        reliefs.Clear();
        reliefTextures.Clear();
        sharedPlaces.Clear();
        sharedPlaceNumber = 0;
        figurePlaces.Clear();
        foliage?.Clear();
        flat?.Clear();
        glows.Clear();
        materials.Clear();
        Weather = null;
        Memory = null;
        HasGroundWithMarks = false;
        HasGlass = false;
        BendsPicture = false;
        HasUprightSprites = false;
        HasLitSprites = false;
        HasLitPaintings = false;
        HasSoftPaintings = false;
    }

    /// <summary>Remembers where a figure stands and gives its number, or 0 for none.</summary>
    private int FindNumber(SpriteFigure? figure)
    {
        if (figure is not SpriteFigure whole)
        {
            return 0;
        }

        if (figurePlaces.Count == 0 || figurePlaces[^1] != whole.StandsAt)
        {
            figurePlaces.Add(whole.StandsAt);
        }

        return figurePlaces.Count;
    }

    /// <summary>Remembers where the next thing comes in the order, and gives the list for it.</summary>
    private FoliageList AddFoliage(int layer)
    {
        foliage ??= new FoliageList();
        items.Add(new DrawItem(DrawKind.Foliage, foliage.Items.Length, layer));
        return foliage;
    }

    /// <summary>Copies the material of the next mesh. The first one that has any also needs an entry for each mesh before it.</summary>
    private void AddMaterial(in MeshInstance mesh)
    {
        if (mesh.Material is not Material material)
        {
            if (materials.Count > 0)
            {
                materials.Add(default);
            }

            return;
        }

        if (materials.Count == 0)
        {
            CollectionsMarshal.SetCount(materials, meshes.Count);
            CollectionsMarshal.AsSpan(materials).Clear();
        }

        materials.Add(MaterialUniforms.From(material, mesh));
    }

    /// <summary>Remembers how the next sprite shines. The first one that does also needs an entry for each sprite before it.</summary>
    private void AddGlow(Glow glow)
    {
        if (glows.Count == 0 && glow != default)
        {
            CollectionsMarshal.SetCount(glows, sprites.Count);
            CollectionsMarshal.AsSpan(glows).Clear();
            glows.Add(glow);
        }
        else if (glows.Count > 0)
        {
            glows.Add(glow);
        }
    }
}
