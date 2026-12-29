// The light of the world that arrives on an upright sprite: the sun with its shadows, the light from everywhere and lamps.

#include "WorldLighting.hlsli"

// A sprite is flat but shows something round, so some light from behind reaches its front too.
static const float SpriteSoftness = 0.6;

// Less than this part of a steep light goes along the ground.
static const float LeastLevelPart = 0.2;

// An upright sprite stands broadside to the sun in the shadow map and to the viewer in the picture. Looking from a point in front of
// both keeps it out of its own shadow.
float FindSunThatArrives(float3 worldPosition, float halfWidth)
{
    float levelPart = max(length(TowardLight.xz), LeastLevelPart);
    return FindLightThatArrives(worldPosition + (TowardLight * (halfWidth / levelPart)), TowardLight, 1.0);
}

float3 FindLightOnSprite(float3 worldPosition, float3 normal, float halfWidth)
{
    float facing = FindShareOfFacing(dot(normal, TowardLight), SpriteSoftness);
    float arriving = FindSunThatArrives(worldPosition, halfWidth);
    return AmbientLight + (DirectLight * facing * arriving) + AddUpLamps(worldPosition, normal, SpriteSoftness);
}
