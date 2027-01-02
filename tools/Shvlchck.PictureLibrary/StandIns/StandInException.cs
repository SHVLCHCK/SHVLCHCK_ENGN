// 270101_code
// 270101_documentation
namespace Shvlchck.PictureLibrary;

/// <summary>A stand-in cannot be swapped. The message says why and what to do.</summary>
internal sealed class StandInException(string message) : Exception(message);
