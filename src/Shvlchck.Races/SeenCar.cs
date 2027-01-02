// 270101_code
// 270101_documentation
namespace Shvlchck.Races;

/// <summary>Another car, as a computer driver sees it.</summary>
/// <param name="Ahead">How far it is ahead along the road, from middle to middle. Below 0, it is behind.</param>
/// <param name="Side">How far it is to the right of the middle of the road.</param>
/// <param name="Speed">How fast it goes along the road, in meters per second.</param>
internal readonly record struct SeenCar(float Ahead, float Side, float Speed);
