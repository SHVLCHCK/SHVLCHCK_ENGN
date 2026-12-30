// Draws a sea on the pictures of what shines. It does not shine, so it only covers what is behind it.
// SDL's rules for Direct3D 12: the results of a fragment shader are named SV_Target<number>.

struct NoLight
{
    float4 OwnColor : SV_Target0;
    float4 Halo : SV_Target1;
};

NoLight main()
{
    NoLight output;
    output.OwnColor = float4(0.0, 0.0, 0.0, 1.0);
    output.Halo = float4(0.0, 0.0, 0.0, 1.0);
    return output;
}
