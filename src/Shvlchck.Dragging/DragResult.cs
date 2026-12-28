// 261227_code
// 261227_documentation
namespace Shvlchck.Dragging;

/// <summary>What happened to a carried thing in one step.</summary>
/// <typeparam name="TThing">What names a thing.</typeparam>
/// <typeparam name="TPlace">What names a place.</typeparam>
/// <param name="End">How its way ended, or <see cref="DragEnd.None"/> when nothing ended in this step.</param>
/// <param name="Thing">The thing whose way ended, or null when nothing ended.</param>
/// <param name="Place">The place where it was let go. It is never null for <see cref="DragEnd.Dropped"/>.</param>
public readonly record struct DragResult<TThing, TPlace>(DragEnd End, TThing? Thing, TPlace? Place)
    where TThing : struct
    where TPlace : struct;
