// 261229_code
// 261228_documentation
namespace Shvlchck.Effects.Tests;

public sealed class EffectCheckerTests
{
    [Fact]
    public void APartThatWaitsForItselfIsFound()
    {
        string first = EffectSamples.Sparks.Replace("\"count\"", "\"startAfter\": \"smoke\", \"count\"");
        string second = EffectSamples.Smoke.Replace("\"perSecond\"", "\"startWith\": \"sparks\", \"perSecond\"");

        Assert.StartsWith("The part \"sparks\" waits for itself", EffectSamples.FindMistake(EffectSamples.Write($"{first}, {second}")));
    }

    [Fact]
    public void APartThatWaitsForNobodyIsFound()
    {
        string part = EffectSamples.Sparks.Replace("\"count\"", "\"startAfter\": \"smok\", \"count\"");

        Assert.Equal(
            "'parts[0].startAfter' is \"smok\". There is no part with this id. Did you mean \"smoke\"?",
            EffectSamples.FindMistake(EffectSamples.Write($"{part}, {EffectSamples.Smoke}")));
    }

    [Theory]
    [InlineData("sparks.cuont", "There is no such value. Did you mean \"sparks.count\"?")]
    [InlineData("sparks.gravity", "The control would change nothing.")]
    [InlineData("sparks.color", "The control would change nothing.")]
    public void AControlThatChangesNothingIsFound(string place, string message)
    {
        string control = $$"""{ "name": "A", "about": "B.", "changes": ["{{place}}"] }""";

        Assert.EndsWith(message, EffectSamples.FindMistake(EffectSamples.Write(EffectSamples.Sparks, $"\"controls\": [{control}],")));
    }

    [Theory]
    [InlineData("\"size\": 0.2", "\"size\": \"swel\"", "'parts[0].size' is \"swel\". There is no such curve. Did you mean \"swell\"?")]
    [InlineData("\"color\": \"hot\"", "\"color\": \"hot\", \"endColor\": \"hott\"", "'parts[0].endColor' is \"hott\". There is no such color in 'colors'. Did you mean \"hot\"?")]
    public void AnUnknownNameIsFound(string old, string changed, string message)
    {
        Assert.Equal(message, EffectSamples.FindMistake(EffectSamples.Write(EffectSamples.Sparks.Replace(old, changed))));
    }

    [Fact]
    public void AColorThatNothingUsesIsFound()
    {
        string json = EffectSamples.Write(EffectSamples.Sparks).Replace("\"hot\": \"#ffaa00\"", "\"hot\": \"#ffaa00\", \"cold\": \"#0000ff\"");

        Assert.StartsWith("Nothing uses the color \"cold\"", EffectSamples.FindMistake(json));
    }

    [Theory]
    [InlineData(3, 0.3, true)]
    [InlineData(4, 0.3, false)]
    [InlineData(4, 0.4, true)]
    [InlineData(4, 0, true)]
    public void MoreThanThreeFlashesInOneSecondAreFound(int count, double secondsBetween, bool isAllowed)
    {
        IEnumerable<string> flashes = Enumerable.Range(0, count).Select(index => FormattableString.Invariant(
            $$"""{ "id": "f{{index}}", "kind": "feel", "start": {{index * secondsBetween}}, "flash": 0.5, "color": "hot", "seconds": 0.1 }"""));
        string json = EffectSamples.Write(string.Join(", ", flashes));

        if (isAllowed)
        {
            Assert.Empty(EffectChecker.Check(System.Text.Encoding.UTF8.GetBytes(json), "test.json", otherFiles: null));
        }
        else
        {
            Assert.StartsWith("The effect flashes 4 times in one second.", EffectSamples.FindMistake(json));
        }
    }

    [Fact]
    public void AValueOfAStyleThatDoesNotFitIsFound()
    {
        string json = EffectSamples.Write(EffectSamples.Sparks, "\"styles\": { \"cartoon\": { \"sparks.life\": 5000 } },");

        Assert.StartsWith("The values of 'styles.cartoon' do not fit.", EffectSamples.FindMistake(json));
    }

    [Fact]
    public void AnEffectNeedsExactlyOneFamily()
    {
        string json = EffectSamples.Write(EffectSamples.Sparks).Replace("\"parts\"", "\"mood\": { \"light\": \"hot\" }, \"parts\"");

        Assert.StartsWith("The file has 'parts' and 'mood'. It needs exactly one of 'parts', 'mood', 'sky', 'brightLight', 'blur', 'screen', 'change', 'water', 'material', 'wind', 'grass', 'weather', 'slime', 'jelly'.", EffectSamples.FindMistake(json));
    }

    [Fact]
    public void WhatBeginsAtTheEndMustEndByItself()
    {
        string last = EffectSamples.Smoke.Replace("\"smoke\"", "\"last\"").Replace("\"perSecond\"", "\"startAfter\": \"smoke\", \"perSecond\"");

        Assert.EndsWith("Give it 'seconds'.", EffectSamples.FindMistake(EffectSamples.Write($"{EffectSamples.Smoke}, {last}")));
    }
}
