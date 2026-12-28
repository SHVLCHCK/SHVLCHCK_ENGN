// How Sprite.frag.hlsl draws a sprite that takes the light of the world: the sun with its shadows, the light from everywhere and lamps.

#include "ColorScale.hlsli"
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

float3 FindLightOnSprite(SpriteCorner input)
{
    float3 normal = input.NormalAndHalfWidth.xyz;
    float facing = FindShareOfFacing(dot(normal, TowardLight), SpriteSoftness);
    float arriving = FindSunThatArrives(input.WorldPosition, input.NormalAndHalfWidth.w);
    return AmbientLight + (DirectLight * facing * arriving) + AddUpLamps(input.WorldPosition, normal, SpriteSoftness);
}

float4 main(SpriteCorner input) : SV_Target0
{
    float4 color = FindColor(input);
    float3 light = FindLightOnSprite(input);

    // The color must not be scaled by its alpha while the light changes it. The small number prevents a division by 0.
    float3 surface = ToLinear(color.rgb / max(color.a, 0.0001));

#ifdef HAS_BRIGHT_LIGHT
    // Nothing is cut off at white here. The last pass does that.
    float3 brightColor = surface * (light + input.Glow.x) * color.a;
    return float4(lerp(brightColor, HazeColor * color.a, FindHazeShare(input.WorldPosition)), color.a);
#else
    // What shines by itself never gets darker than that.
    float3 litColor = max(FromLinear(saturate(surface * light)) * color.a, color.rgb * input.Glow.x);

#ifdef HAS_HAZE
    litColor = AddHaze(litColor, color.a, input.WorldPosition);
#endif

    return float4(litColor, color.a);
#endif
}
