    // The rest of what a guise needs. These come from GuiseUniforms.cs, in the same order.
    float4 EdgeColor; // Red, green, blue, and how wide the glowing border is.
    float4 Look; // The form, the way, the strength and the share.
    float4 Border; // The roughness, the char, the halo, and how many pieces the figure has.
    float4 OwnLight; // How bright the thing is by itself, how strong its halo is, 1 for light, and 1 for haze.
    float4 MiddleOfFigure; // As all places below, it is seen from the middle of the thing and turns with it. Then half the width of a sprite.
    float4 Source; // The point where it begins, or the lamp. Then how far the lamp reaches.
    float4 Way; // The side that goes first, or where a cone of light shines. Then how fast its edge gets dark.
    float4 Viewer; // Where the viewer is in the world, or the way to them. Then 1 for a place.
    float4 Extra; // How dark the cone begins, how high the light is for its width, the pixels in one unit, and 1 for something solid.
    float4 Piece; // The number of the piece, how ragged the pieces are, how much longer they are than wide, and how far it has come loose.
    float4 Seeds[16]; // The middle of two pieces in each.
