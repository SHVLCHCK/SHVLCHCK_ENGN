// The colors in textures are sRGB, a scale made for the eye. Light can only be added up and multiplied on a linear scale.
float3 ToLinear(float3 color)
{
    float3 dark = color / 12.92;
    float3 bright = pow((max(color, 0.04045) + 0.055) / 1.055, 2.4);
    return lerp(bright, dark, step(color, 0.04045));
}

float3 FromLinear(float3 color)
{
    float3 dark = color * 12.92;
    float3 bright = (1.055 * pow(max(color, 0.0031308), 1.0 / 2.4)) - 0.055;
    return lerp(bright, dark, step(color, 0.0031308));
}
