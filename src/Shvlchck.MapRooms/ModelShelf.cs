// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.MapRooms;

/// <summary>Makes shapes on the graphics card from the models of a <see cref="ModelsFile"/>.</summary>
/// <example>
/// <code>
/// ModelShelf models = new(ModelsFile.Load(context.Data, "models.json"), pictures, context.Graphics);
/// ModelMeshes barrel = models.Create("barrel");
/// // In each picture:
/// barrel.Draw(frame, RoomShapes.ToWorld(new Vector2(3.5f, 4f)), Quaternion.Identity);
/// </code>
/// </example>
/// <param name="file">The models.</param>
/// <param name="pictures">The pictures.</param>
/// <param name="graphics">The graphics card.</param>
public sealed class ModelShelf(ModelsFile file, PictureShelf pictures, GraphicsDevice graphics)
{
    /// <summary>Its colors come from the corners of the shapes.</summary>
    private readonly Material plain = new() { Roughness = 1f };

    /// <summary>Gives a model.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The model.</returns>
    /// <exception cref="ArgumentException">Thrown when there is none with this name. The message lists those that there are.</exception>
    public PieceModel Get(string name)
    {
        return file.Models.TryGetValue(name, out PieceModel? model)
            ? model
            : throw new ArgumentException($"There is no model '{name}'. There are: {string.Join(", ", file.Models.Keys)}.", nameof(name));
    }

    /// <summary>Creates a builder for many models that never move, such as everything that stands in a room. They are then drawn together.</summary>
    /// <returns>The empty builder, for <see cref="Create(ModelBuilder)"/>.</returns>
    public ModelBuilder CreateBuilder()
    {
        return new ModelBuilder(file.Line, file.LineColor, file.TilesPerPicture);
    }

    /// <summary>Makes the shapes of one model, whose middle is at the place 0.</summary>
    /// <param name="name">Its name.</param>
    /// <returns>The shapes. Dispose them when nothing draws them anymore.</returns>
    /// <exception cref="ArgumentException">Thrown when there is no such model.</exception>
    public ModelMeshes Create(string name)
    {
        ModelBuilder builder = CreateBuilder();
        builder.Add(Get(name), Vector3.Zero);
        return Create(builder);
    }

    /// <summary>Makes the shapes of everything in a builder.</summary>
    /// <param name="builder">The builder.</param>
    /// <returns>The shapes. Dispose them when nothing draws them anymore.</returns>
    public ModelMeshes Create(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return new ModelMeshes([.. builder.Create().Select(CreateInstance)]);
    }

    private MeshInstance CreateInstance(ModelSurface surface)
    {
        Mesh mesh = graphics.CreateMesh(surface.Shape);
        MeshInstance instance = surface.Kind.Picture is string picture ? new MeshInstance(mesh, pictures.Get(picture)) : new MeshInstance(mesh, plain);
        return instance with { IsLit = !surface.Kind.Glows && !surface.Kind.IsLine };
    }
}

/// <summary>The shapes of one or many models on the graphics card.</summary>
public sealed class ModelMeshes : IDisposable
{
    private readonly MeshInstance[] surfaces;

    internal ModelMeshes(MeshInstance[] surfaces)
    {
        this.surfaces = surfaces;
    }

    /// <summary>Frees the shapes. The pictures stay.</summary>
    public void Dispose()
    {
        foreach (MeshInstance surface in surfaces)
        {
            surface.Mesh.Dispose();
        }
    }

    /// <summary>Draws all of it where it was put into its builder.</summary>
    /// <param name="frame">The frame.</param>
    public void Draw(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);

        foreach (MeshInstance surface in surfaces)
        {
            frame.Draw(surface);
        }
    }

    /// <summary>Draws all of it at a place.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="place">Where it is.</param>
    /// <param name="turn">How it is turned.</param>
    /// <param name="height">How high it is. 1 is as high as in its file.</param>
    public void Draw(Frame frame, Vector3 place, Quaternion turn, float height = 1f)
    {
        ArgumentNullException.ThrowIfNull(frame);

        foreach (MeshInstance surface in surfaces)
        {
            frame.Draw(surface with { Position = place, Rotation = turn, Scale = new Vector3(1f, height, 1f) });
        }
    }
}
