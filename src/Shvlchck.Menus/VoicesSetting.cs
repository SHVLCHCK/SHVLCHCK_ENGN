// 261229_code
// 261229_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Menus;

/// <summary>What the player wants to hear when somebody speaks.</summary>
/// <remarks>
/// It has the same names and numbers as <c>VoiceMode</c> of the library for voices, which menus do not need. So a game with voices writes
/// <c>speech.Mode = (VoiceMode)settings.VoicesOrFirst</c>.
/// </remarks>
[JsonConverter(typeof(DataEnumConverter<VoicesSetting>))]
public enum VoicesSetting
{
    /// <summary>Each voice speaks as it was made: some say real words, and others murmur.</summary>
    WordsAndMurmurs,

    /// <summary>Everybody murmurs.</summary>
    OnlyMurmurs,

    /// <summary>Nobody is heard.</summary>
    Silent,
}
