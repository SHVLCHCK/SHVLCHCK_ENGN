// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>Whether a mesh shows the marks of a <see cref="GroundMemory"/>. Only the ground should, and not what stands on it.</summary>
public enum GroundMarks
{
    /// <summary>It shows none.</summary>
    None,

    /// <summary>Only the snow on it shows them. This is for hard ground, such as a street.</summary>
    InSnow,

    /// <summary>The ground itself shows them, and the snow on it too. This is for sand, mud and soil.</summary>
    InGround,
}
