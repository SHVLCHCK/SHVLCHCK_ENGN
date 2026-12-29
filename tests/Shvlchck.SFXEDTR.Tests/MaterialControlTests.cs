// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;
using Shvlchck.Tests.Shared;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>The simple controls of materials, as somebody sees them who has just opened one.</summary>
[Collection(GraphicsCardTests.CollectionName)]
public sealed class MaterialControlTests : IDisposable
{
    private const string Folder = "effects/materials/";

    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), canTakeScreenshots: true, screenSize: new ScreenSize(1280, 720));

    public static TheoryData<string> Names => [.. Directory
        .EnumerateFiles(Path.Combine(SavedSchema.FindRepository(), "editors/SFXEDTR/src/data", Folder), "*.json")
        .Select(path => Path.GetFileNameWithoutExtension(path))
        .Order(StringComparer.Ordinal)];

    public void Dispose()
    {
        editor.Dispose();
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void EveryControlIsSeenAtOnce(string name)
    {
        // Only lava moves, so it needs a moment.
        const int Steps = 60;
        const int Seen = 300;
        ShelfEffect material = editor.Game.Library.Find($"{Folder}{name}.json")!;
        IReadOnlyList<EffectControl> controls = material.File.Controls!;
        ControlPictures pictures = new(editor);
        pictures.Open(material);
        pictures.TakeWith(null, 1f, Steps);
        Assert.Equal(0, pictures.CountChanges(pictures.TakeWith(null, 1f, Steps), pictures.TakeWith(null, 1f, Steps)));

        for (int index = 0; index < controls.Count; index++)
        {
            Image least = pictures.TakeWith(index, value: 0f, Steps);
            Image most = pictures.TakeWith(index, controls[index].Most ?? 2f, Steps);

            int changes = pictures.CountChanges(least, most);
            Assert.True(changes > Seen, $"The control '{controls[index].Name}' of {name} can hardly be seen. It changes {changes} pixels.");
        }
    }
}
