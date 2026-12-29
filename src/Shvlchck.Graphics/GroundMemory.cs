// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>
/// Remembers what went over the ground around a place: footprints, wheel tracks, grass that was trodden down, and fog that somebody walked through.
/// Use it with <see cref="Frame.UseGroundMemory"/>.
/// </summary>
/// <remarks>
/// It covers a square seen from above, which goes along when the game calls <see cref="Follow"/>. The cells are fixed to the world, so no mark
/// moves or gets softer then. What leaves the square is forgotten.<br/>
/// Call <see cref="Press"/> when something steps or rolls on the ground, <see cref="Stir"/> when somebody goes through fog, and
/// <see cref="Step"/> once in each step of the game. The same calls always give the same marks, and nothing here makes garbage. A memory in which
/// nothing changes costs no time.<br/>
/// Marks are only seen. The ground itself keeps its shape, so nothing can stumble over a mark or lie lower in one.
/// </remarks>
public sealed class GroundMemory
{
    /// <summary>The most cells along one side.</summary>
    public const int MostCells = 1024;

    private readonly MemoryArea area;

    /// <param name="reach">How far the marks reach to each side of the place that the memory follows, in units of the world.</param>
    /// <param name="cellSize">
    /// How large a cell is. A footprint needs cells of at most a tenth of its length. Smaller ones cost more memory and time.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a number is not above 0.</exception>
    /// <exception cref="ArgumentException">Thrown when the square would have more than <see cref="MostCells"/> cells along one side.</exception>
    public GroundMemory(float reach = 10f, float cellSize = 0.025f)
    {
        NumberCheck.ThrowIfNotAboveZero(reach, nameof(reach));
        NumberCheck.ThrowIfNotAboveZero(cellSize, nameof(cellSize));

        // One tile more than needed, because the square moves by whole tiles.
        float tileSize = cellSize * DentLayer.CellsPerTile;
        float tiles = MathF.Ceiling(2f * reach / tileSize) + 1f;

        if (tiles > MostCells / DentLayer.CellsPerTile)
        {
            float farthest = ((MostCells / DentLayer.CellsPerTile) - 1) * tileSize / 2f;
            throw new ArgumentException(
                FormattableString.Invariant($"With cells of {cellSize}, a memory can reach at most {farthest} units to each side, but {reach} were asked for. ")
                    + "Choose larger cells or a shorter reach.",
                nameof(reach));
        }

        Reach = reach;
        CellSize = cellSize;
        area = new MemoryArea((int)tiles, tileSize);
        Dents = new DentLayer(area);
        Grass = new TroddenLayer(area);
        Air = new StirredLayer(area);
        area.MoveTo(Middle);
    }

    /// <summary>Gets how far the marks reach to each side of <see cref="Middle"/>. They fade away over the last part of it.</summary>
    public float Reach { get; }

    /// <summary>Gets how large a cell is.</summary>
    public float CellSize { get; }

    /// <summary>Gets the X and Z of the place around which it remembers.</summary>
    public Vector2 Middle { get; private set; }

    /// <summary>Gets or sets how deep something can be pressed down at most, such as how deep the snow is, in units of the world.</summary>
    /// <remarks>Pressing the same place again makes it no deeper than the deepest press, and never deeper than this.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float MostDepth
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(MostDepth));
            field = value;
        }
    } = 0.12f;

    /// <summary>Gets or sets how high the ground rises beside a mark, as a part of its depth, from 0 for not at all to 1.</summary>
    /// <remarks>Fresh snow has about 0.2, dry sand 0.4 and mud 0.6.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not a number from 0 to 1.</exception>
    public float Edge
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotPart(value, nameof(Edge));
            field = value;
        }
    } = 0.35f;

    /// <summary>Gets or sets after how many seconds a mark in the ground is full again, or null for never.</summary>
    /// <remarks>It fills evenly. Pressing it again begins a new time.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float? SecondsToFill
    {
        get;
        set
        {
            ThrowIfNoTime(value, nameof(SecondsToFill));
            field = value;
        }
    }

    /// <summary>Gets or sets after how many seconds trodden grass stands again, or null for never. It lies still at first, and then gets up slowly.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float? SecondsToRise
    {
        get;
        set
        {
            ThrowIfNoTime(value, nameof(SecondsToRise));
            field = value;
        }
    } = 20f;

    /// <summary>Gets or sets after how many seconds fog is closed again.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number above 0.</exception>
    public float SecondsToClose
    {
        get;
        set
        {
            NumberCheck.ThrowIfNotAboveZero(value, nameof(SecondsToClose));
            field = value;
        }
    } = 6f;

    /// <summary>Gets whether it remembers nothing at all.</summary>
    public bool IsEmpty => Dents.IsEmpty && Grass.IsEmpty && Air.IsEmpty;

    internal DentLayer Dents { get; }

    internal TroddenLayer Grass { get; }

    internal StirredLayer Air { get; }

    /// <summary>How wide the whole square is, with the part that is only there so that it can move.</summary>
    internal float Width => area.TilesPerSide * area.TileSize;

    /// <summary>Remembers around another place from now on, mostly where the player is. Marks that are too far away from it are forgotten.</summary>
    /// <param name="place">The X and Z of the place in the world.</param>
    /// <exception cref="ArgumentException">Thrown when a part is not an ordinary number.</exception>
    public void Follow(Vector2 place)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        Middle = place;

        if (!area.MoveTo(place))
        {
            return;
        }

        foreach (int tile in area.NewTiles)
        {
            Dents.Forget(tile);
            Grass.Forget(tile);
            Air.Forget(tile);
        }
    }

    /// <summary>Presses a shape into the ground and lays the grass there down. What is outside of the square is left out.</summary>
    /// <param name="press">The shape, such as <see cref="GroundPress.Foot"/> or <see cref="GroundPress.Wheel"/>.</param>
    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    public void Press(in GroundPress press)
    {
        press.ThrowIfImpossible();

        if (press.Depth > 0f)
        {
            Dents.Press(press, MostDepth, Edge);
        }

        if (press.Flattens > 0f)
        {
            Grass.Press(press);
        }
    }

    /// <summary>Pushes the air above the ground aside, so that fog opens there and swirls. Call it in every step while somebody goes.</summary>
    /// <param name="place">The X and Z of where they are.</param>
    /// <param name="velocity">How fast they go along X and Z, in units for each second.</param>
    /// <param name="radius">How wide the fog opens to each side. For somebody who walks, 0.8 is usual.</param>
    /// <exception cref="ArgumentException">Thrown when one of the numbers is not possible.</exception>
    public void Stir(Vector2 place, Vector2 velocity, float radius)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        NumberCheck.ThrowIfNotFinite(velocity, nameof(velocity));
        NumberCheck.ThrowIfNotAboveZero(radius, nameof(radius));
        Air.Stir(place, velocity, radius);
    }

    /// <summary>Lets marks fill up, grass get up and fog close. Call it once in every step.</summary>
    /// <param name="stepSeconds">The length of the step. With 0, everything stays as it is.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is not an ordinary number from 0 up.</exception>
    public void Step(float stepSeconds)
    {
        NumberCheck.ThrowIfBelowZero(stepSeconds, nameof(stepSeconds));

        if (stepSeconds == 0f)
        {
            return;
        }

        if (SecondsToFill is float toFill)
        {
            Dents.Fill(stepSeconds / toFill);
        }

        if (SecondsToRise is float toRise)
        {
            Grass.Rise(stepSeconds / toRise);
        }

        Air.Close(stepSeconds, SecondsToClose);
    }

    /// <summary>Forgets everything at once.</summary>
    public void Clear()
    {
        for (int tile = 0; tile < area.TileCount; tile++)
        {
            Dents.Forget(tile);
            Grass.Forget(tile);
            Air.Forget(tile);
        }
    }

    /// <summary>Says what is remembered at a place, for a game that wants to know whether somebody went there.</summary>
    /// <param name="place">The X and Z of the place in the world.</param>
    /// <returns>What is there. Outside of the square, nothing is.</returns>
    public GroundMark Find(Vector2 place)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));
        (float depth, float rise) = Dents.Find(place);
        return new GroundMark(depth, rise, Grass.Find(place), Air.Find(place));
    }

    private static void ThrowIfNoTime(float? seconds, string name)
    {
        if (seconds is float value)
        {
            NumberCheck.ThrowIfNotAboveZero(value, name);
        }
    }
}
