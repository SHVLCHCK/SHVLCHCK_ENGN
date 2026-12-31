// Places a sprite that can be a part of a figure, such as an arm. SpriteFigure.cs says what that means, and PartOfFigure.cs has the numbers.
// Include it after RightOf, UpOf and RightOfViewer of the scene.

// The place in RightOf and UpOf for sprites that are upright.
static const uint Upright = 2;

float2 TurnOnSprite(float2 place, float angle)
{
    float sine;
    float cosine;
    sincos(angle, sine, cosine);
    return float2((place.x * cosine) - (place.y * sine), (place.x * sine) + (place.y * cosine));
}

// Gives a place in the world. A sprite that is a whole thing has only zeros at the end, and they change nothing.
float3 PlaceOnFigure(float3 center, float2 turned, uint facing, float2 toFigure, float extraHeight)
{
    // In the shadow map, the figure stands broadside to the light, so its parts go around the place where it stands. In the picture, both
    // directions are the same.
    float fromFigure = -dot(float3(toFigure.x, 0.0, toFigure.y), RightOfViewer.xyz);
    float3 placed = center + ((RightOf[Upright].xyz - RightOfViewer.xyz) * fromFigure);
    return placed + (RightOf[facing].xyz * turned.x) + (UpOf[facing].xyz * (turned.y * (1.0 + extraHeight)));
}
