// What water needs that is more than still: the waves of a sea, the way of a river, foam, and light patterns on the ground below it.
// A shader says before which of them it has. Still water has none, and pays for none.
// SDL's rules: the uniform buffers of a fragment shader are in space3, and those of a vertex shader in space1.

#if defined(HAS_WAVES) || defined(HAS_FLOW)
#define HAS_MOVING_SURFACE
#endif

#if defined(HAS_MOVING_SURFACE) || defined(HAS_LIGHT_PATTERNS)

static const int MostWaves = 16;

#ifdef IS_VERTEX_SHADER
cbuffer MovingWater : register(b2, space1)
#else
cbuffer MovingWater : register(b3, space3)
#endif
{
    // These come from MovingWaterUniforms.cs, in the same order.
    float3 FoamLight; // The color of foam on the linear scale.
    float FoamAmount;
    float3 CrestLight; // The color of light that comes through a wave.
    float LightPatterns; // How strong the light patterns on the ground are.
    float2 SeaMiddle; // Where the mesh of the sea is, which follows the viewer.
    float SeaHeight; // The Y of the sea without waves.
    float HighestWave; // How far a wave can reach above that.
    float WaveCount;
    float FoamMoment; // How many seconds are between two moments at which foam can have begun.
    float IsAboveWaves; // Whether the viewer is above the surface of the sea.
    float FlowSpeed; // How many times faster the river is than its mesh says.
    float FlowCycles; // How many times the ripples of the river began again.
    float FlowCycleSeconds;
    float FoamTime; // It turns the pattern of the foam into another one.
    float LongestWave;

    // For each wave: its direction with how many radians a unit has, where it is, and how high it is above the middle.
    float4 Waves[MostWaves];

    // For each wave: which part of the way to folding it goes, how many radians it goes in a second, and its length.
    float4 WaveShapes[MostWaves];
};

#endif

#ifdef HAS_WAVES

// Which part of the way behind a crest is water, when nobody can see where the wave ends.
static const float CrestThickness = 0.3;

#endif
