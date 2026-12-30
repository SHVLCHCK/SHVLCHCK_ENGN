// The haze between the viewer and what is far away. A shader with haze defines HAS_HAZE and has the world position of its pixel.
// Without that word, the same shaders come out exactly as they were before there was haze.

cbuffer Haze : register(b1, space3)
{
    // These come from HazeUniforms.cs, in the same order.
    float3 Eye;
    float HazeStart;
    float3 HazeColor;
    float HalvingsPerUnit; // How often each unit of the way halves what is left of the color.
    float MostHaze;
    float3 UnusedByHaze;
};

// Mixes a premultiplied color with the haze in front of it. What is see-through gets less haze, because what is behind it has its own.
float3 AddHaze(float3 color, float alpha, float3 worldPosition)
{
    float way = max(distance(worldPosition, Eye) - HazeStart, 0.0);
    float amount = min(1.0 - exp2(-way * HalvingsPerUnit), MostHaze);
    return lerp(color, HazeColor * alpha, amount);
}

#ifdef HAS_BRIGHT_LIGHT

// Gives how much the haze takes from what is at a place. In bright light, the color of the haze is on the linear scale already.
float FindHazeShare(float3 worldPosition)
{
    float way = max(distance(worldPosition, Eye) - HazeStart, 0.0);
    return min(1.0 - exp2(-way * HalvingsPerUnit), MostHaze);
}

#endif
