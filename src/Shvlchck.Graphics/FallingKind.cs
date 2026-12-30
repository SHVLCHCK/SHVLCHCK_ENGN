// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics;

/// <summary>What falls from the sky in a <see cref="Weather"/>.</summary>
public enum FallingKind
{
    /// <summary>Fast streaks that splash where they land. They make the world wet.</summary>
    Rain,

    /// <summary>Small balls of ice that bounce once. They leave a little white on the ground.</summary>
    Hail,

    /// <summary>Slow flakes that sway. They make the world white.</summary>
    Snow,

    /// <summary>Dark flakes that turn while they fall. Some of them glow with <see cref="Weather.Glow"/>, and they cover the ground as snow does.</summary>
    Ash,
}
