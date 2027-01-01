// 270101_code
// 270101_documentation
namespace Shvlchck.Cli.Places;

/// <summary>A place cannot be copied, or a stand-in cannot be swapped. The message says why and what to do.</summary>
internal sealed class PlaceException(string message) : Exception(message);
