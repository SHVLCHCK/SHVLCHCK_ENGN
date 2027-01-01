// 270101_code
// 270101_documentation
namespace Shvlchck.Walk.Playing;

/// <summary>The person waited for something that did not come. The message says for what, and is ready to show.</summary>
internal sealed class LostException(string message) : Exception(message);
