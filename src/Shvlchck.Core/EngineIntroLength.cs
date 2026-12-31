// 261230_code
// 261230_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Core;

/// <summary>Which video of the engine a game shows when it starts.</summary>
[JsonConverter(typeof(DataEnumConverter<EngineIntroLength>))]
public enum EngineIntroLength
{
    /// <summary>The whole one, which has 15 seconds.</summary>
    Full,

    /// <summary>The short one, which has 4 seconds.</summary>
    Short,
}
