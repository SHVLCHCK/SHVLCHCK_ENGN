// 261227_code
// 261227_documentation
namespace Shvlchck.CallASpade.Tests;

/// <summary>
/// Tests that draw run one after another. When a game that draws ends, it switches the graphics off for the others in the same program, and
/// those tests would be skipped without anybody noticing.
/// </summary>
[CollectionDefinition(CollectionName)]
public sealed class GraphicsCardTests
{
    public const string CollectionName = "Graphics card";
}
