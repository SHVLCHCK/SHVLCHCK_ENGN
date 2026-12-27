// 261227_code
// 261227_documentation
namespace Shvlchck.Particles;

/// <summary>From where a game shows its particles. Everywhere, Y is up for a particle: that is where it rises, and from where it falls.</summary>
public enum ParticleView
{
    /// <summary>A flat world seen from the side. X points right and Y up.</summary>
    Flat,

    /// <summary>
    /// A flat world whose ground is seen from above at a slant. X is the place to the right, Z the place up the picture on the ground, and
    /// Y the height above it. A particle is drawn at X and at Z + Y. <see cref="ParticleCloud.GetPlace"/> makes such a place.
    /// </summary>
    FromAbove,

    /// <summary>A world with depth and a perspective camera. The particles always face the camera.</summary>
    Space,
}
