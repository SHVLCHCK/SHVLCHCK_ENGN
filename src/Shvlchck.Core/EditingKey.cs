// 261228_code
// 261228_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Core;

/// <summary>The keys that move through text and between controls. A <see cref="Keystroke"/> has one of them.</summary>
[JsonConverter(typeof(DataEnumConverter<EditingKey>))]
public enum EditingKey
{
    /// <summary>The left arrow key.</summary>
    Left,

    /// <summary>The right arrow key.</summary>
    Right,

    /// <summary>The up arrow key.</summary>
    Up,

    /// <summary>The down arrow key.</summary>
    Down,

    /// <summary>The Home key.</summary>
    Home,

    /// <summary>The End key.</summary>
    End,

    /// <summary>The Page Up key.</summary>
    PageUp,

    /// <summary>The Page Down key.</summary>
    PageDown,

    /// <summary>The Backspace key, which removes what is before the cursor.</summary>
    Backspace,

    /// <summary>The Delete key, which removes what is after the cursor.</summary>
    Delete,

    /// <summary>One of the two Enter keys.</summary>
    Enter,

    /// <summary>The Escape key.</summary>
    Escape,

    /// <summary>The Tab key.</summary>
    Tab,

    /// <summary>The space bar. While the player types into a field, a space arrives as text instead.</summary>
    Space,
}
