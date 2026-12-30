// 261229_code
// 261229_documentation
namespace Shvlchck.Graphics.Rendering;

/// <summary>Something that a game made and that has memory on the graphics card. The device releases it when the game ends.</summary>
internal interface ICardMemory
{
    /// <summary>Gives the memory back. Only the device calls this.</summary>
    void Release();
}
