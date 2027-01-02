// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Placeholders;

namespace Shvlchck.Games.Spaces.LightAndWeather.Materials;

/// <summary>A row of blocks that differ only in their material. The camera goes from one to the next.</summary>
internal sealed class MaterialsSpace : ISpace
{
    /// <summary>How far the floor goes in every direction.</summary>
    private const float FloorSize = 200f;

    private readonly SpaceTools tools;
    private readonly MaterialsFile file;
    private readonly EffectSurface[] surfaces;
    private readonly EffectSurface floor;
    private readonly Surroundings surroundings;
    private float shownPlace;
    private float previousShownPlace;
    private float degrees;
    private float previousDegrees;

    public MaterialsSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(MaterialsFile.FileName, MaterialsFile.Format);
        surfaces = [.. file.Things.Select(thing => EffectSurface.Load(tools.Data, thing.File))];

        if (surfaces.Length == 0)
        {
            throw DataMistake.In(MaterialsFile.FileName, "There must be at least one thing.");
        }

        floor = EffectSurface.Load(tools.Data, file.Floor);

        foreach (EffectSurface surface in surfaces)
        {
            // Glass is as thick as the thing that is made of it.
            surface.Material.Thickness = file.Size;
        }

        // The mirrored picture is taken once, in front of the middle of the row.
        float length = (surfaces.Length - 1) * file.SpaceBetween;
        surroundings = new Surroundings { Place = new Vector3(length / 2f, file.Size, file.Size * 2f) };
    }

    /// <summary>The number of the thing in front of the camera.</summary>
    public int Chosen { get; private set; }

    public bool AreBalls { get; private set; }

    public Material ChosenMaterial => surfaces[Chosen].Material;

    public string TopText => file.TopText.Fill(
        ("material", surfaces[Chosen].Name),
        ("wet", ChosenMaterial.Wetness > 0f ? file.WetText : file.DryText));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        float seconds = 1f / tools.StepsPerSecond;
        int way = (input.WasPressed("move-right") ? 1 : 0) - (input.WasPressed("move-left") ? 1 : 0);
        Chosen = Math.Clamp(Chosen + way, 0, surfaces.Length - 1);
        AreBalls ^= input.WasPressed("use");

        if (input.WasPressed("change"))
        {
            ChosenMaterial.Wetness = ChosenMaterial.Wetness > 0f ? 0f : 1f;
        }

        previousShownPlace = shownPlace;
        shownPlace = float.Lerp(FindPlace(Chosen), shownPlace, MathF.Pow(0.5f, seconds / file.SecondsForHalf));
        previousDegrees = degrees;
        degrees += file.DegreesPerSecond * seconds;

        foreach (EffectSurface surface in surfaces)
        {
            surface.Step(seconds);
        }
    }

    public void Draw(Frame frame, float blend)
    {
        WorldPainter worlds = tools.Worlds;
        frame.UseCamera(file.Camera.Create(new Vector3(float.Lerp(previousShownPlace, shownPlace, blend), 0f, 0f)));
        worlds.UseDaylight(frame);
        frame.UseSurroundings(surroundings);
        frame.Draw(new MeshInstance(worlds.Cube, floor.Material)
        {
            Position = new Vector3(0f, -0.5f, 0f),
            Scale = new Vector3(FloorSize, 1f, FloorSize),
        });

        foreach (WorldBlock block in file.Blocks)
        {
            worlds.DrawBlock(frame, block);
        }

        Quaternion turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(float.Lerp(previousDegrees, degrees, blend)));

        for (int index = 0; index < surfaces.Length; index++)
        {
            DrawThing(frame, index, turn);
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("chosen", Chosen);
        state.Add("material", surfaces[Chosen].Name);
        state.Add("wetness", ChosenMaterial.Wetness);
        state.Add("areBalls", AreBalls);
        state.Add("shownPlace", shownPlace);
    }

    private void DrawThing(Frame frame, int index, Quaternion turn)
    {
        Vector3 middle = new(FindPlace(index), file.Size * 0.6f, 0f);
        frame.Draw(new MeshInstance(AreBalls ? tools.Worlds.Ball : tools.Worlds.Cube, surfaces[index].Material)
        {
            Position = middle,
            Rotation = turn,
            Scale = new Vector3(file.Size),
        });

        if (file.Things[index].Light is ThingLight light)
        {
            Vector3 place = middle + new Vector3(0f, 0f, file.Size);
            frame.Draw(new Lamp(light.Reach) { Position = place, Color = light.Color, Strength = light.Strength });
        }
    }

    private float FindPlace(int index)
    {
        return index * file.SpaceBetween;
    }
}
