// 261228_code
// 261228_documentation
using System.Reflection;
using System.Text.Json.Serialization;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The parts with which somebody can begin. A new kind of part in the engine needs one too.</summary>
public sealed class ReadyPartsTests : IDisposable
{
    private readonly HeadlessGame<EffectsEditor> editor = HeadlessGame.Start(start => new EffectsEditor(start));

    private IReadOnlyList<ReadyMadePart> Parts => editor.Game.Library.ReadyParts;

    public void Dispose()
    {
        editor.Dispose();
    }

    [Fact]
    public void EveryKindOfTheEngineCanBeAddedAndHasSomethingReady()
    {
        IEnumerable<string> kinds = typeof(EffectPart).GetCustomAttributes<JsonDerivedTypeAttribute>()
            .Select(kind => (string)kind.TypeDiscriminator!)
            .Order(StringComparer.Ordinal);

        Assert.Equal(kinds, PartKind.All.Select(kind => kind.Name).Order(StringComparer.Ordinal));
        Assert.Equal(kinds, Parts.Select(part => part.Kind).Distinct().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void EveryReadyPartIsAnEffectWithoutMistakes()
    {
        Assert.All(Parts, part => Assert.True(EffectShelf.IsRight(part.Text), part.Name));
        Assert.Equal(Parts.Count, Parts.Select(part => part.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(Parts, part => Assert.EndsWith(".", part.About, StringComparison.Ordinal));
    }

    [Fact]
    public void EveryReadyPartCanBeAddedToEveryEffect()
    {
        foreach (ShelfEffect effect in editor.Game.Library.Effects.Where(effect => effect.File.Parts is not null))
        {
            string text = new EffectDocument(effect).SavedText;

            foreach (ReadyMadePart part in Parts)
            {
                string added = PartEdits.Add(text, PartSet.Take(part.Text, effect.File.Style), out _);

                Assert.True(EffectShelf.IsRight(added), $"{part.Name} in {effect.File.Name}");
            }
        }
    }
}
