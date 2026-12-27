// 261226_code
// 261226_documentation
namespace Shvlchck.Travel;

/// <summary>What the file of an area has for going from one to another, for <see cref="ExitCheck"/>.</summary>
/// <param name="FileName">The file of the area.</param>
/// <param name="Exits">The ways out, by their names.</param>
/// <param name="Places">The names of the places where somebody can arrive.</param>
public sealed record AreaLinks(string FileName, IReadOnlyDictionary<string, AreaExit> Exits, IReadOnlyCollection<string> Places);
