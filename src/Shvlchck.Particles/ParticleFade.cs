// 261227_code
// 261227_documentation
using System.Text.Json.Serialization;
using Shvlchck.Core;

namespace Shvlchck.Particles;

/// <summary>How a particle becomes see-through while it gets older.</summary>
[JsonConverter(typeof(DataEnumConverter<ParticleFade>))]
public enum ParticleFade
{
    /// <summary>It stays as it is, and is gone at the end of its time.</summary>
    None,

    /// <summary>It fades by the same amount all the time.</summary>
    Even,

    /// <summary>It stays solid for long, and fades mostly at the end, such as a clod of earth.</summary>
    Late,

    /// <summary>It fades mostly at the beginning, such as smoke.</summary>
    Early,
}
