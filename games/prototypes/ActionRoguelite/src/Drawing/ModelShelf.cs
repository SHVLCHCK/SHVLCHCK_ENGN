// 261231_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Pieces;
using Shvlchck.Graphics;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Makes shapes on the graphics card from the models in <c>models.json</c>.</summary>
/// <param name="file">The models.</param>
/// <param name="pictures">The pictures.</param>
/// <param name="graphics">The graphics card.</param>
internal sealed class ModelShelf(ModelsFile file, PictureShelf pictures, GraphicsDevice graphics)
{
    /// <summary>Its colors come from the corners of the shapes.</summary>
    private readonly Material plain = new() { Roughness = 1f };

    /// <summary>Gives a model.</summary>
    /// <exception cref="ShvlchckException">Thrown when there is none with this name.</exception>
    public PieceModel Get(string name)
    {
        return file.Models.TryGetValue(name, out PieceModel? model)
            ? model
            : throw DataMistake.In(ModelsFile.FileName, $"There is no model '{name}'.");
    }

    public ModelBuilder CreateBuilder()
    {
        return new ModelBuilder(file.Line, file.LineColor, file.TilesPerPicture);
    }

    /// <summary>Makes the shapes of one model, whose middle is at the place 0.</summary>
    public ModelMeshes Create(string name)
    {
        ModelBuilder builder = CreateBuilder();
        builder.Add(Get(name), Vector3.Zero);
        return Create(builder);
    }

    /// <summary>Makes the shapes of everything in a builder.</summary>
    public ModelMeshes Create(ModelBuilder builder)
    {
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
internal sealed class ModelMeshes(MeshInstance[] surfaces) : IDisposable
{
    /// <summary>Frees the shapes. The pictures stay.</summary>
    public void Dispose()
    {
        foreach (MeshInstance surface in surfaces)
        {
            surface.Mesh.Dispose();
        }
    }

    /// <summary>Draws all of it where it is.</summary>
    public void Draw(Frame frame)
    {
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
        foreach (MeshInstance surface in surfaces)
        {
            frame.Draw(surface with { Position = place, Rotation = turn, Scale = new Vector3(1f, height, 1f) });
        }
    }
}
