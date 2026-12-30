// 261230_code
// 261230_documentation
using Shvlchck.Graphics;

namespace Shvlchck.Editors.Shelf;

/// <summary>The pictures of the case. <c>art/wood.py</c> makes them. One that is missing is null, and a plain color stands in for it.</summary>
internal sealed class WoodPictures(Func<string, SpriteSheet?> load)
{
    public static IReadOnlyList<string> Names { get; } =
    [
        "wall", "rail", "board-1", "board-2", "upright-left", "upright-right", "end-1", "end-2", "end-3", "end-4",
        "cartridge-shadow", "foot-shadow",
    ];

    public SpriteSheet? Wall { get; } = load("wall");

    public SpriteSheet? Rail { get; } = load("rail");

    /// <summary>The boards take turns, so that two neighbors are not the same.</summary>
    public IReadOnlyList<SpriteSheet?> Boards { get; } = [load("board-1"), load("board-2")];

    public SpriteSheet? LeftUpright { get; } = load("upright-left");

    public SpriteSheet? RightUpright { get; } = load("upright-right");

    public SpriteSheet? LeftBoardEnd { get; } = load("end-1");

    public SpriteSheet? RightBoardEnd { get; } = load("end-2");

    public SpriteSheet? LeftRailEnd { get; } = load("end-3");

    public SpriteSheet? RightRailEnd { get; } = load("end-4");

    public SpriteSheet? CartridgeShadow { get; } = load("cartridge-shadow");

    public SpriteSheet? FootShadow { get; } = load("foot-shadow");
}
