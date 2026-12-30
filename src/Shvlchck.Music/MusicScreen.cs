// 261230_code
// 261230_documentation
namespace Shvlchck.Music;

/// <summary>What the player looks at while the music plays. It only decides how loud the music is.</summary>
public enum MusicScreen
{
    /// <summary>The game goes on.</summary>
    Playing,

    /// <summary>The title or another menu.</summary>
    Menu,

    /// <summary>The game stands still behind a menu.</summary>
    Pause,
}
