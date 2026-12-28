// 261228_code
// 261228_documentation
using System.Text;
using Shvlchck.Core;
using Shvlchck.Engine;
using Shvlchck.Tests.Shared;

namespace Shvlchck.Samples.Tests.Guide;

/// <summary>Checks what docs/man/AI-Guide.md promises about buttons, sliders and text fields.</summary>
[Collection(SavedPicture.CollectionName)]
public sealed class NoteToolTests : IDisposable
{
    private readonly GameData data = GuideTests.OpenEditorData();

    public void Dispose()
    {
        data.Dispose();
    }

    /// <summary>These lines are in the guide.</summary>
    [Fact]
    public void ANoteIsWrittenUndoneAndSaved()
    {
        using HeadlessGame<NoteTool> tool = HeadlessGame.Start(start => new NoteTool(start), data: data);

        tool.Play("""
            press key tab
            type "Für Zoë"
            press key tab
            press key end
            """);
        Assert.Equal(new Note("Für Zoë", 3f), tool.Game.Note);

        tool.Play("press key z with control");
        Assert.Equal(new Note("Für Zoë", 1f), tool.Game.Note);

        tool.Play("""
            press key tab
            press key tab
            press key enter
            answer save with my-note.txt
            wait 1 step
            """);
        Assert.Equal("Für Zoë", Encoding.UTF8.GetString(Assert.Single(tool.WrittenFiles).Value));
        Assert.Equal("Saved", tool.Game.Message);
    }
}
