// Draws how far away a mesh is. MeshDistance.vert.hlsl places its corners.

#include "Distance.hlsli"

float main(float4 position : SV_Position) : SV_Target0
{
    return FindDistance(position.z);
}
