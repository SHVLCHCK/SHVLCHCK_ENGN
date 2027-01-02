// 270102_code
// 270102_documentation
using System.Numerics;
using System.Runtime.InteropServices;
using Shvlchck.Core;
using Shvlchck.Graphics.Rendering;
using Shvlchck.Graphics.Sdl3;
using Shvlchck.Platform.Sdl3;

namespace Shvlchck.Graphics;

/// <summary>The connection to the graphics card. A game gets it when it loads, to make its textures and meshes.</summary>
/// <remarks>
/// Textures and meshes stay on the graphics card until the game ends. The engine then frees them. A game can free one earlier
/// with <see cref="Texture.Dispose"/> or <see cref="Mesh.Dispose"/>.
/// </remarks>
public sealed unsafe class GraphicsDevice : IDisposable
{
    /// <summary>More copies than the largest texture of any graphics card can have.</summary>
    private const float MostCopies = 32f;

    private readonly HashSet<Texture> textures = [];
    private readonly HashSet<Mesh> meshes = [];

    /// <summary>Everything else that a game can free.</summary>
    private readonly HashSet<ICardMemory> cardMemories = [];
    private readonly List<EyeMemory> eyeMemories = [];
    private readonly List<SurroundingsMemory> surroundingsMemories = [];
    private readonly SdlGpuSampler* smoothSampler;
    private readonly SdlGpuSampler* pixelatedSampler;
    private readonly SdlGpuSampler* smoothCopiesSampler;
    private readonly SdlGpuSampler* pixelatedCopiesSampler;
    private readonly SdlGpuSampler* pictureSampler;

    /// <summary>False for a device that only pretends, so that a game can run on a computer without a graphics card.</summary>
    private readonly bool hasCard;

    /// <summary>Draws every <see cref="DrawnPicture"/>, or null before the first one.</summary>
    private SceneRenderer? pictureRenderer;

    /// <summary>One white pixel, or null before something needs it.</summary>
    private Texture? white;

    private bool isDisposed;

    private GraphicsDevice()
    {
        hasCard = false;
    }

    /// <param name="debugMode">Makes SDL check every call. It is slow, so only tests use it.</param>
    internal GraphicsDevice(bool debugMode)
    {
        hasCard = true;
        Handle = SdlGpu.CreateDevice(SdlGpuShaderFormats.Dxil | SdlGpuShaderFormats.Msl, debugMode, driverName: null);

        if (Handle == null)
        {
            throw SdlError.Create(
                "No suitable graphics card was found. The engine needs Direct3D 12 on Windows or Metal on macOS. "
                    + "Updating the graphics driver may help.",
                GraphicsErrorCodes.NoSuitableGraphicsCard);
        }

        smoothSampler = CreateSampler(SdlGpuFilter.Linear);
        pixelatedSampler = CreateSampler(SdlGpuFilter.Nearest);
        smoothCopiesSampler = CreateSamplerForCopies(SdlGpuFilter.Linear, mostSamples: 8f);
        pixelatedCopiesSampler = CreateSamplerForCopies(SdlGpuFilter.Nearest, mostSamples: 1f);
        pictureSampler = CreateSampler(SdlGpuFilter.Linear, SdlGpuSamplerAddressMode.ClampToEdge);
    }

    /// <summary>The SDL device, or null after the device is disposed. A device that only pretends never has one.</summary>
    internal SdlGpuDevice* Handle { get; private set; }

    /// <summary>
    /// Gets a texture of one white pixel, for plain squares, boxes and everything else that has only the color of its tint. It belongs to the
    /// device, so never dispose it.
    /// </summary>
    public Texture White => white ??= CreateWhite();

    /// <summary>
    /// Whether a <see cref="TextureCache"/> has to wait for its pictures. The engine says so when nobody plays, because screenshots would
    /// otherwise depend on how fast the computer is.
    /// </summary>
    internal bool WaitsForPictures { get; set; }

    /// <summary>How many textures and meshes the game has freed. A frame compares it to notice that one was freed too early.</summary>
    internal int FreedCount { get; private set; }

    /// <summary>Makes a device that needs no graphics card. Its textures and meshes can be put on a frame, but nobody sees them.</summary>
    internal static GraphicsDevice CreateWithoutCard()
    {
        return new GraphicsDevice();
    }

    /// <summary>Copies a picture to the graphics card, so that it can be drawn.</summary>
    /// <remarks>
    /// A picture that is drawn smaller than it is loses some of its pixels, and others jump in and out while it moves. That is what the
    /// smaller copies are for: a picture on something tilted, moving or far away in 3D then stays calm. They need a third more memory.
    /// In a picture with several parts, such as a sheet of cards, choose only as many copies as the width and height of a part can be
    /// halved without a remainder. With more, the colors of neighbors mix at their edges, which nobody sees when these have the same color.
    /// </remarks>
    /// <param name="image">The picture. Changing it later does not change the texture.</param>
    /// <param name="filter">How the texture looks when it is drawn larger, smaller or turned.</param>
    /// <param name="smallerCopies">
    /// How many smaller copies the texture gets for things that are farther away, each half as wide and high as the one before. The
    /// graphics card mixes the two that fit best. There are never more than it takes to get to a single pixel.
    /// </param>
    /// <returns>The texture.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the number of copies is below 0.</exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the graphics card cannot take the texture, for example because its memory is full.
    /// </exception>
    public Texture CreateTexture(Image image, TextureFilter filter = TextureFilter.Smooth, int smallerCopies = 0)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentOutOfRangeException.ThrowIfNegative(smallerCopies);
        ObjectDisposedException.ThrowIf(isDisposed, this);
        return CreatePreparedTexture(PreparedPicture.From(image, smallerCopies), filter);
    }

    /// <summary>Copies a picture to the graphics card that another thread may have prepared.</summary>
    internal Texture CreatePreparedTexture(PreparedPicture picture, TextureFilter filter)
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);

        if (!hasCard)
        {
            return new Texture(this, null, picture.Width, picture.Height, filter, picture.SmallerCopies, picture.IsSeeThrough);
        }

        SdlGpuTextureCreateInfo createInfo = new()
        {
            Format = SdlGpuTextureFormat.Rgba8,
            Usage = SdlGpuTextureUsages.Sampler,
            Width = (uint)picture.Width,
            Height = (uint)picture.Height,
            LayerCountOrDepth = 1,
            LevelCount = (uint)picture.Levels.Count,
        };

        SdlGpuTexture* handle = SdlGpu.CreateTexture(Handle, in createInfo);
        SdlGpuError.ThrowIfNull(handle, $"Could not make a {picture.Width} by {picture.Height} texture.");

        // The device owns the texture from here on, so a failure further on does not leak it.
        Texture texture = new(this, handle, picture.Width, picture.Height, filter, picture.SmallerCopies, picture.IsSeeThrough);
        textures.Add(texture);
        GpuUpload.ToTexture(this, texture, picture);
        return texture;
    }

    /// <summary>Makes the texture of a <see cref="DrawnPicture"/>, which the graphics card fills itself.</summary>
    internal Texture CreateDrawnTexture(int width, int height, TextureFilter filter, bool isSeeThrough)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(width, Image.LargestSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(height, Image.LargestSize);
        ObjectDisposedException.ThrowIf(isDisposed, this);

        if (!hasCard)
        {
            return new Texture(this, null, width, height, filter, smallerCopies: 0, isSeeThrough);
        }

        SdlGpuTextureCreateInfo createInfo = new()
        {
            Format = SdlGpuTextureFormat.Rgba8,
            Usage = SdlGpuTextureUsages.ColorTarget | SdlGpuTextureUsages.Sampler,
            Width = (uint)width,
            Height = (uint)height,
            LayerCountOrDepth = 1,
            LevelCount = 1,
        };
        SdlGpuTexture* handle = SdlGpu.CreateTexture(Handle, in createInfo);
        SdlGpuError.ThrowIfNull(handle, $"Could not make a {width} by {height} picture to draw on.");
        Texture texture = new(this, handle, width, height, filter, smallerCopies: 0, isSeeThrough);
        textures.Add(texture);
        return texture;
    }

    /// <summary>Gives the renderer that all drawn pictures share. Edges are always smooth, because such pictures are often small.</summary>
    internal SceneRenderer GetPictureRenderer()
    {
        return pictureRenderer ??= new SceneRenderer(
            this,
            SdlGpuTextureFormat.Rgba8,
            new EdgeSmoothing(isWanted: true, TextWriter.Null).ChooseSampleCount(this, SdlGpuTextureFormat.Rgba8));
    }

    /// <summary>Gives what eyes are used to. It stays on the graphics card until the game ends, because it is only a few bytes.</summary>
    internal EyeMemory GetEyeMemory(EyeAdaptation eyes)
    {
        if (eyes.Memory?.Device != this)
        {
            eyes.Memory = new EyeMemory(this);
            eyeMemories.Add(eyes.Memory);
        }

        return eyes.Memory;
    }

    /// <summary>Gives the picture of what is around a place. It stays on the graphics card until the game ends.</summary>
    internal SurroundingsMemory GetSurroundingsMemory(Surroundings surroundings)
    {
        if (surroundings.Memory?.Device != this)
        {
            surroundings.Memory = new SurroundingsMemory(this);
            surroundingsMemories.Add(surroundings.Memory);
        }

        return surroundings.Memory;
    }

    /// <summary>Copies a shape to the graphics card, so that it can be drawn.</summary>
    /// <param name="data">The shape.</param>
    /// <returns>The mesh.</returns>
    /// <exception cref="ShvlchckException">
    /// Thrown when the graphics card cannot take the mesh, for example because its memory is full.
    /// </exception>
    public Mesh CreateMesh(MeshData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        ObjectDisposedException.ThrowIf(isDisposed, this);

        GpuMeshVertex[] vertices = new GpuMeshVertex[data.Vertices.Length];
        Vector3[] normals = MeshNormals.Find(data);
        bool isSeeThrough = false;
        float reach = 0f;

        for (int index = 0; index < vertices.Length; index++)
        {
            reach = MathF.Max(reach, data.Vertices[index].Position.Length());
            vertices[index] = GpuMeshVertex.From(data.Vertices[index], normals[index]);
            isSeeThrough |= vertices[index].Color.Alpha < byte.MaxValue;
        }

        if (!hasCard)
        {
            return new Mesh(this, null, null, data.Indices.Length, isSeeThrough, LevelArea.Find(data)) { Reach = reach };
        }

        SdlGpuBuffer* vertexBuffer = CreateBuffer(SdlGpuBufferUsages.Vertex, vertices.Length * sizeof(GpuMeshVertex));
        SdlGpuBuffer* indexBuffer = CreateBuffer(SdlGpuBufferUsages.Index, data.Indices.Length * sizeof(int));
        Mesh mesh = new(this, vertexBuffer, indexBuffer, data.Indices.Length, isSeeThrough, LevelArea.Find(data)) { Reach = reach };
        meshes.Add(mesh);

        GpuUpload.ToBuffer(this, vertexBuffer, MemoryMarshal.AsBytes<GpuMeshVertex>(vertices));
        GpuUpload.ToBuffer(this, indexBuffer, MemoryMarshal.AsBytes(data.Indices));
        return mesh;
    }

    /// <summary>Keeps the places of many copies of a mesh, so that one command draws them all. Draw them with a <see cref="CopiedMesh"/>.</summary>
    /// <param name="copies">Where they are and how each one looks, at most <see cref="MeshCopies.MostCopies"/>. The order makes no difference.</param>
    /// <returns>The copies. They stay on the graphics card until the game ends or their <see cref="MeshCopies.Dispose"/> frees them.</returns>
    /// <exception cref="ArgumentException">Thrown when there are too many, or when one of their numbers is not possible.</exception>
    public MeshCopies CreateMeshCopies(ReadOnlySpan<MeshCopy> copies)
    {
        ObjectDisposedException.ThrowIf(isDisposed, this);
        MeshCopies created = new(this, copies);
        cardMemories.Add(created);
        return created;
    }

    /// <summary>Puts grass on the ground. Draw it with a <see cref="Grass"/>.</summary>
    /// <param name="ground">The shape of the ground, in units of the world. Grass grows only on sides that face up.</param>
    /// <param name="plan">How much grass grows where. The same plan on the same ground always gives the same blades.</param>
    /// <returns>The places of the blades.</returns>
    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible, or when there would be too many blades.</exception>
    /// <exception cref="ShvlchckException">Thrown when the memory of the graphics card is full.</exception>
    public GrassField CreateGrassField(MeshData ground, GrassPlan plan)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(plan);
        ObjectDisposedException.ThrowIf(isDisposed, this);
        plan.ThrowIfImpossible();
        (GrassBlade[] blades, CopyGroup[] groups) = GrassScatterer.Scatter(ground, plan);
        GrassField field = new(this, blades, groups, hasCard);
        cardMemories.Add(field);
        field.Fill(blades);
        return field;
    }

    /// <summary>The engine calls this when the game ends. It is hidden from games, which must not call it.</summary>
    void IDisposable.Dispose()
    {
        isDisposed = true;

        if (Handle == null)
        {
            return;
        }

        pictureRenderer?.Dispose();

        foreach (EyeMemory memory in eyeMemories)
        {
            memory.Dispose();
        }

        foreach (SurroundingsMemory memory in surroundingsMemories)
        {
            memory.Dispose();
        }

        foreach (Texture texture in textures)
        {
            SdlGpu.ReleaseTexture(Handle, texture.Handle);
        }

        foreach (Mesh mesh in meshes)
        {
            ReleaseBuffers(mesh);
        }

        foreach (ICardMemory memory in cardMemories)
        {
            memory.Release();
        }

        SdlGpu.ReleaseSampler(Handle, smoothSampler);
        SdlGpu.ReleaseSampler(Handle, pixelatedSampler);
        SdlGpu.ReleaseSampler(Handle, smoothCopiesSampler);
        SdlGpu.ReleaseSampler(Handle, pixelatedCopiesSampler);
        SdlGpu.ReleaseSampler(Handle, pictureSampler);
        SdlGpu.DestroyDevice(Handle);
        Handle = null;
    }

    /// <summary>Frees a texture before the game ends. SDL waits until the graphics card has finished with it.</summary>
    internal void Free(Texture texture)
    {
        FreedCount++;

        // Nothing is left to do when the device ended first, or when it only pretends.
        if (textures.Remove(texture) && Handle != null)
        {
            SdlGpu.ReleaseTexture(Handle, texture.Handle);
        }
    }

    /// <summary>Frees a mesh before the game ends. SDL waits until the graphics card has finished with it.</summary>
    internal void Free(Mesh mesh)
    {
        FreedCount++;

        if (meshes.Remove(mesh) && Handle != null)
        {
            ReleaseBuffers(mesh);
        }
    }

    /// <summary>Frees copies or grass before the game ends. SDL waits until the graphics card has finished with them.</summary>
    internal void Free(ICardMemory memory)
    {
        FreedCount++;

        if (cardMemories.Remove(memory) && Handle != null)
        {
            memory.Release();
        }
    }

    internal SdlGpuBuffer* CreateBuffer(SdlGpuBufferUsages usage, int size)
    {
        SdlGpuBufferCreateInfo createInfo = new() { Usage = usage, Size = (uint)size };
        SdlGpuBuffer* buffer = SdlGpu.CreateBuffer(Handle, in createInfo);
        SdlGpuError.ThrowIfNull(buffer, $"Could not get {size} bytes of memory on the graphics card.");
        return buffer;
    }

    internal SdlGpuTransferBuffer* CreateTransferBuffer(SdlGpuTransferBufferUsage usage, int size)
    {
        SdlGpuTransferBufferCreateInfo createInfo = new() { Usage = usage, Size = (uint)size };
        SdlGpuTransferBuffer* buffer = SdlGpu.CreateTransferBuffer(Handle, in createInfo);
        SdlGpuError.ThrowIfNull(buffer, $"Could not get {size} bytes of memory to exchange with the graphics card.");
        return buffer;
    }

    internal SdlGpuCommandBuffer* StartCommands()
    {
        SdlGpuCommandBuffer* commandBuffer = SdlGpu.AcquireCommandBuffer(Handle);
        SdlGpuError.ThrowIfNull(commandBuffer, "Could not start giving commands to the graphics card.");
        return commandBuffer;
    }

    /// <param name="filter">How the texture looks when it is drawn larger, smaller or turned.</param>
    /// <param name="hasSmallerCopies">True for a texture with smaller copies. All others look exactly as if there was no such thing.</param>
    internal SdlGpuSampler* GetSampler(TextureFilter filter, bool hasSmallerCopies = false)
    {
        return (filter, hasSmallerCopies) switch
        {
            (TextureFilter.Pixelated, false) => pixelatedSampler,
            (TextureFilter.Pixelated, true) => pixelatedCopiesSampler,
            (_, true) => smoothCopiesSampler,
            _ => smoothSampler,
        };
    }

    /// <summary>Reads a picture that the graphics card has drawn, smoothly and without repeating it beyond its edges.</summary>
    internal SdlGpuSampler* GetPictureSampler()
    {
        return pictureSampler;
    }

    private Texture CreateWhite()
    {
        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        return CreateTexture(pixel);
    }

    private void ReleaseBuffers(Mesh mesh)
    {
        SdlGpu.ReleaseBuffer(Handle, mesh.VertexBuffer);
        SdlGpu.ReleaseBuffer(Handle, mesh.IndexBuffer);
    }

    /// <param name="filter">How to read between two pixels.</param>
    /// <param name="beyondEdges">Meshes may repeat a texture. Sprites never look outside their region, so it makes no difference to them.</param>
    private SdlGpuSampler* CreateSampler(
        SdlGpuFilter filter, SdlGpuSamplerAddressMode beyondEdges = SdlGpuSamplerAddressMode.Repeat)
    {
        SdlGpuSamplerCreateInfo createInfo = new()
        {
            MinifyFilter = filter,
            MagnifyFilter = filter,
            MipmapMode = filter,
            AddressModeU = beyondEdges,
            AddressModeV = beyondEdges,
            AddressModeW = beyondEdges,
        };

        return CreateSampler(in createInfo);
    }

    /// <summary>Makes a sampler that mixes the two copies of a texture that fit best.</summary>
    /// <param name="larger">How to read between two pixels of a texture that is drawn larger than it is.</param>
    /// <param name="mostSamples">
    /// How many places may be read for a pixel of a tilted surface, which looks sharper than a copy that fits its short side. With more
    /// than 1, the graphics card reads everything smoothly.
    /// </param>
    private SdlGpuSampler* CreateSamplerForCopies(SdlGpuFilter larger, float mostSamples)
    {
        SdlGpuSamplerCreateInfo createInfo = new()
        {
            MinifyFilter = SdlGpuFilter.Linear,
            MagnifyFilter = larger,
            MipmapMode = SdlGpuFilter.Linear,
            AddressModeU = SdlGpuSamplerAddressMode.Repeat,
            AddressModeV = SdlGpuSamplerAddressMode.Repeat,
            AddressModeW = SdlGpuSamplerAddressMode.Repeat,
            MaxLod = MostCopies,
            EnableAnisotropy = mostSamples > 1f ? (byte)1 : (byte)0,
            MaxAnisotropy = mostSamples,
        };

        return CreateSampler(in createInfo);
    }

    private SdlGpuSampler* CreateSampler(in SdlGpuSamplerCreateInfo createInfo)
    {
        SdlGpuSampler* sampler = SdlGpu.CreateSampler(Handle, in createInfo);
        SdlGpuError.ThrowIfNull(sampler, "Could not prepare the graphics card for textures.");
        return sampler;
    }
}
