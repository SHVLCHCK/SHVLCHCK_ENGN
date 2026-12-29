// What a change from one picture to the next is like. ChangeLook.cs explains the numbers.

cbuffer Change : register(b0, space3)
{
    float4 Moment; // The width of the picture for a height of 1, how far the change has come, a number for chance, and the height in pixels.
    float4 Form; // The number of ChangeForm.cs, the count, the width of the border, and whether a color comes between the pictures.
    float4 Place; // The point where it begins, and the side.
    float4 EdgeColor;
    float4 HotColor;
    float4 Between;
};
