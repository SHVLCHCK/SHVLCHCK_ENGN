// 261229_code
// 261228_documentation
using System.Text;
using System.Text.Json.Nodes;
using Shvlchck.Core;
using Shvlchck.Editors.SFXEDTR;
using Shvlchck.Editors.SFXEDTR.Manual;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Graphics;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>Makes whole effects only with the mouse and the keyboard, as somebody does who never opens a file.</summary>
public sealed class BuildingTests : IDisposable
{
    private readonly HeadlessGame<EffectsEditor> editor =
        HeadlessGame.Start(start => new EffectsEditor(start), screenSize: new ScreenSize(1440, 860));

    private readonly EditorHand hand;

    public BuildingTests()
    {
        hand = new EditorHand(editor);
        hand.Play("wait 3 steps");
    }

    public void Dispose()
    {
        editor.Dispose();
    }

    /// <summary>Writes a part with its colors in place of their names, because a name can be another one.</summary>
    private static string ReplaceColors(EffectPart part, EffectFile file)
    {
        string text = part.ToString();

        foreach ((string valueName, string? color) in part.GetColorNames())
        {
            if (color is not null)
            {
                string property = char.ToUpperInvariant(valueName[0]) + valueName[1..];
                text = text.Replace($" {property} = {color},", $" {property} = {file.Colors[color]},", StringComparison.Ordinal);
            }
        }

        return text;
    }

    /// <summary>Cold air that somebody breathes out. It goes in the direction of the effect.</summary>
    [Fact]
    public void AFrostBreathIsMadeFromAReadyPart()
    {
        hand.MakeEffect("Frost breath", beginning: 0, ready: "Steam");
        hand.Type("Name", "Breath");
        hand.Choose("They come", (int)PartFlow.StreamForAWhile);
        hand.SetNumber("seconds", 1.2f);
        hand.SetNumber("perSecond", 34f);
        hand.SetColor("##color color", "#bfe8ff");
        AddValue("forwardSpeed");
        hand.SetNumber("forwardSpeed", 5f, 7f);
        hand.AddPart("Glitter");
        hand.Type("Name", "Ice");
        hand.SetColor("##color color", "#e8f8ff");
        AddValue("forwardSpeed");
        hand.SetNumber("forwardSpeed", 4f, 8f);
        hand.AddPart("Hiss");

        SaveAndCheck("effects/fire-and-blasts/frost-breath.json", parts: 3);
        Assert.True(editor.Game.EffectPage.Stage.HasSecondPoint);
    }

    /// <summary>Light that rises around somebody who got better at something.</summary>
    [Fact]
    public void GettingBetterIsMadeFromReadyParts()
    {
        hand.MakeEffect("Getting better", beginning: 0, ready: "Ring");
        hand.SetColor("##color color", "#ffd860");
        hand.SetNumber("size", 4f);
        hand.AddPart("Glitter");
        hand.Type("Name", "Rising light");
        hand.SetColor("##color color", "#ffe9a0");
        AddValue("rising");
        hand.SetNumber("rising", 2f, 3.5f);
        hand.AddPart("Flash");
        hand.SetNumber("size", 3f);
        hand.Choose("Begins", 1);
        hand.SetNumber("start", 0.25f);
        hand.AddPart("Magic");

        SaveAndCheck("effects/fire-and-blasts/getting-better.json", parts: 4);
    }

    /// <summary>Glass that bursts, falls and jumps, with a little dust.</summary>
    [Fact]
    public void ABrokenWindowIsMadeFromReadyParts()
    {
        hand.MakeEffect("Broken window", beginning: 0, ready: "Splinters of glass");
        hand.SetNumber("count", 40f);
        hand.Click("Copy part");
        hand.Type("Name", "Small glass");
        hand.SetNumber("size", 0.05f, 0.12f);
        hand.SetNumber("count", 60f);
        hand.AddPart("Glitter");
        hand.AddPart("Cloud of dust");
        hand.SetNumber("count", 6f);
        hand.AddPart("Small bang");

        SaveAndCheck("effects/fire-and-blasts/broken-window.json", parts: 5);
    }

    private void AddValue(string name)
    {
        if (!hand.CanFind("Add a value"))
        {
            hand.Click("Show everything");
        }

        JsonObject part = JsonNode.Parse(hand.Document.History.Current)!["parts"]!.AsArray().OfType<JsonObject>()
            .First(part => part["id"]!.GetValue<string>() == hand.Document.ChosenPart);
        string[] missing = [.. PartValues.List(part).Select(value => value.Name).Where(value => PartValues.CanAdd(part, value, isBurstTarget: false))];
        hand.Choose("Add a value", 1 + Array.IndexOf(missing, name));
    }

    private void SaveAndCheck(string name, int parts)
    {
        Assert.Equal(parts, hand.File.Parts!.Count);
        hand.Click("Save");
        Assert.False(editor.Game.EffectPage.HasUnsavedChanges);
        Assert.NotNull(editor.Game.Library.Find(name));
        hand.Click("Play (F3)");
        hand.Play("move mouse to 640 790\nwait 24 steps");
        Assert.True(editor.Game.EffectPage.Stage.ThingCount > 0);
    }

    [Fact]
    public void ABigBlastIsBuiltFromNothing()
    {
        ShelfEffect original = editor.Game.Library.Find("effects/fire-and-blasts/big-blast.json")!;
        JsonObject recipe = JsonNode.Parse(Encoding.UTF8.GetString(original.Contents))!.AsObject();
        Dictionary<string, string> readyParts = new()
        {
            ["light"] = "Flash of light",
            ["flash"] = "Flash",
            ["star"] = "Flash",
            ["jolt"] = "Short jolt",
            ["fireball"] = "Ball of fire",
            ["ring"] = "Ring",
            ["wave"] = "Ring of air",
            ["dust"] = "Cloud of dust",
            ["stones"] = "Falling pieces",
            ["trails"] = "Fire",
            ["streaks"] = "Trail of what flies",
            ["embers"] = "Rising embers",
            ["smoke"] = "Smoke",
            ["boom"] = "Bang",
        };

        hand.MakeEffect("My big blast", beginning: 1);
        new RecipeBuilder(hand, original.File, recipe).Build(readyParts);

        EffectFile built = hand.File;
        Assert.Equal((original.File.About, original.File.Spot, original.File.Height), (built.About, built.Spot, built.Height));
        Assert.Equal(original.File.Parts!.Count, built.Parts!.Count);

        foreach (EffectPart part in original.File.Parts)
        {
            Assert.Equal(ReplaceColors(part, original.File), ReplaceColors(built.Parts.First(other => other.Id == part.Id), built));
        }

        Assert.Equal(
            original.File.Controls!.Select(control => (control.Name, control.About, control.Most, string.Join(", ", control.Changes))),
            built.Controls!.Select(control => (control.Name, control.About, control.Most, string.Join(", ", control.Changes))));

        hand.Click("Save");
        Assert.False(editor.Game.EffectPage.HasUnsavedChanges);
        Assert.NotNull(editor.Game.Library.Find("effects/fire-and-blasts/my-big-blast.json"));
    }
}
