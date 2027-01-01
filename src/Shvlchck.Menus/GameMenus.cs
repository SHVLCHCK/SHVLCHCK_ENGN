// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>What the file with the menus has in every game, for data files. A game adds its own menus in a record that inherits from it.</summary>
/// <remarks>
/// The file is usually <c>menus.json</c>. <see cref="PlayerPages"/> makes the pages that every game has from it, and
/// <see cref="MenuFlow{TScreen, TAction}"/> leads from one menu to the next.
/// </remarks>
public abstract record GameMenus
{
    /// <summary>Gets the sizes and colors that all menus share.</summary>
    [DataValue("The sizes and colors that all menus share.")]
    public required MenuStyle Style { get; init; }

    /// <summary>Gets the page on which players choose their keys and buttons.</summary>
    [DataValue("The page on which players choose their keys and buttons. It opens on the page for settings.")]
    public required ControlsScreen Keys { get; init; }

    /// <summary>Gets what the menus say when the player's files are damaged or cannot be saved.</summary>
    [DataValue("What the menus say when the player's settings are damaged or cannot be saved.")]
    public required PlayerFileTexts PlayerFiles { get; init; }
}
