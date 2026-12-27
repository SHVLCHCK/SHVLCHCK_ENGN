// 261226_code
// 261226_documentation
using Shvlchck.Core;

namespace Shvlchck.Conversations;

/// <summary>Something that is wrong at a place in a file.</summary>
/// <param name="Path">The names that lead to it, as <see cref="JsonPlaceFinder.FindValue"/> takes them.</param>
/// <param name="Message">What is wrong and how to correct it.</param>
internal readonly record struct ConversationProblem(string Path, string Message);
