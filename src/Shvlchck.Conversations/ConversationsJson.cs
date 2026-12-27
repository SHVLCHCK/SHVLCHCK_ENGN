// 261226_code
// 261226_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Conversations;

/// <summary>The code that .NET generates for reading conversations.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ConversationFile))]
internal sealed partial class ConversationsJson : JsonSerializerContext;
