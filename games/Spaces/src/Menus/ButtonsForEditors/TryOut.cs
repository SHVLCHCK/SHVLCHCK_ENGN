// 270101_code
// 270101_documentation
using Shvlchck.Core;

namespace Shvlchck.Games.Spaces.Menus.ButtonsForEditors;

/// <summary>What can be changed on the page. Every change makes a new one, so that it can be undone.</summary>
internal sealed record TryOut
{
    public string Name { get; init; } = "Größe für Zoë";

    public string Notes { get; init; } = "Several lines.\nLong ones break between words.";

    public bool IsRepeated { get; init; } = true;

    public bool HasSmoke { get; init; } = true;

    public float Smoke { get; init; } = 1f;

    public float Seconds { get; init; } = 1.6f;

    public int Style { get; init; }

    public Color Main { get; init; } = new(1f, 0.54f, 0.19f);
}
