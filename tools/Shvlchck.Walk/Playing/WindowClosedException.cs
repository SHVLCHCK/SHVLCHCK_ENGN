// 270101_code
// 270101_documentation
namespace Shvlchck.Walk.Playing;

/// <summary>Somebody closed the window while the walk went on.</summary>
internal sealed class WindowClosedException() : Exception("The window was closed before the walk was over. Nothing was compared.");
