// 261228_code
// 261228_documentation
namespace Shvlchck.Panels;

/// <summary>What is different about an area. Several can be joined with <c>|</c>.</summary>
[Flags]
public enum AreaOptions
{
    /// <summary>The area has its own background, room at its sides and a border that can be dragged, and it scrolls when it is too full.</summary>
    None = 0,

    /// <summary>Its border cannot be dragged.</summary>
    FixedSize = 1,

    /// <summary>It has no background, so that what the program draws before the controls can be seen.</summary>
    SeeThrough = 2,

    /// <summary>What is in it reaches to its sides. This is for an area that only holds other areas.</summary>
    NoPadding = 4,

    /// <summary>There is no line between it and the next area. This is for an area with <see cref="FixedSize"/>.</summary>
    NoLine = 8,
}
