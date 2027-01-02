// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Placeholders;

/// <summary>Everything that draws stand-ins in a game. Make one when the game loads, and give it to whatever draws.</summary>
/// <remarks>
/// It draws people, things and worlds as blocks with plain colors, so that a game can be played before it has pictures. Each painter reads its
/// file when somebody uses it for the first time, so a game without rooms in 3D does not need <c>placeholder_rooms.json</c>.
/// </remarks>
/// <param name="data">The game's data.</param>
/// <param name="graphics">The graphics card.</param>
/// <param name="stepsPerSecond">How many steps make one second, which is <c>stepsPerSecond</c> in <c>game.json</c>.</param>
public sealed class PlaceholderPainters(GameData data, GraphicsDevice graphics, int stepsPerSecond)
{
    /// <summary>Gets what draws blocks and lines on flat maps. Its file is <c>placeholder_blocks.json</c>.</summary>
    /// <exception cref="ShvlchckException">Thrown at the first use when the file is missing or has a mistake.</exception>
    public BlockPainter Blocks => field ??= new BlockPainter(Data, Graphics);

    /// <summary>Gets what makes rooms in 3D. Its file is <c>placeholder_rooms.json</c>.</summary>
    /// <exception cref="ShvlchckException">Thrown at the first use when the file is missing or has a mistake.</exception>
    public RoomPainter Rooms => field ??= new RoomPainter(Data, Graphics);

    /// <summary>Gets what draws blocks and balls in open worlds in 3D. Its file is <c>placeholder_worlds.json</c>.</summary>
    /// <exception cref="ShvlchckException">Thrown at the first use when the file is missing or has a mistake.</exception>
    public WorldPainter Worlds => field ??= new WorldPainter(Data, Graphics);

    internal GameData Data { get; } = data ?? throw new ArgumentNullException(nameof(data));

    internal GraphicsDevice Graphics { get; } = graphics ?? throw new ArgumentNullException(nameof(graphics));

    internal int StepsPerSecond { get; } = stepsPerSecond;
}
