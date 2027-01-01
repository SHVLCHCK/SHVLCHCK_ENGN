// 270101_code
// 270101_documentation
using System.Text.Json.Serialization;

namespace Shvlchck.Core;

/// <summary>What the player hears when somebody speaks.</summary>
[JsonConverter(typeof(DataEnumConverter<VoiceMode>))]
public enum VoiceMode
{
    /// <summary>Each voice speaks as the voice editor made it: some say real words, and others murmur.</summary>
    WordsAndMurmurs,

    /// <summary>Everybody murmurs, also a voice that could say real words.</summary>
    OnlyMurmurs,

    /// <summary>
    /// Nobody is heard. A line still takes its time, so that text and mouths can follow it. The music does not get quieter.
    /// </summary>
    Silent,
}
