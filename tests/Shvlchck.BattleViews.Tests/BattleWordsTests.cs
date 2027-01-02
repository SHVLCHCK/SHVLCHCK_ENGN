// 270101_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Battles;
using Shvlchck.Battles.Tests;
using Shvlchck.Core;
using Shvlchck.Grids;

namespace Shvlchck.BattleViews.Tests;

public sealed class BattleWordsTests
{
    private static readonly GridPointerSettings Pointing = new() { SecondsBeforeRepeat = 0.3f, SecondsBetweenRepeats = 0.1f };

    private readonly BattleWords words = new(TestLook.Texts, TestLook.Look, TestLook.FileName);

    [Fact]
    public void TheTopSaysHowTheBattleStands()
    {
        Battle battle = TestBattle.Draw("S.r");

        Assert.Equal("Welcome.\nLevel: Normal", words.WriteTop(battle, isChoosingLevel: true));
        Assert.Equal("Round 1 of 10. Yours", words.WriteTop(battle, isChoosingLevel: false));
    }

    [Fact]
    public void TheChoiceSaysWhatItWouldDo()
    {
        Battle battle = TestBattle.Draw("Sr.");
        BattleChooser chooser = new(battle, Pointing);
        chooser.Step(default, stepSeconds: 0.1f);
        Assert.StartsWith("SMITH: hammer.", words.WriteChoice(battle, chooser, doneCount: 0), StringComparison.Ordinal);

        chooser.Step(new BattleChooserInput { Pointer = new GridPointerInput { MousePlace = new Vector2(1.5f, 0.5f), IsMouseUsed = true } }, stepSeconds: 0.1f);

        Assert.Equal("SMITH: hammer.  RAT loses 2. RAT is out.\nHelp.", words.WriteChoice(battle, chooser, doneCount: 0));
    }

    /// <summary>The same text again shall make no garbage.</summary>
    [Fact]
    public void NothingIsWrittenAnewWhileNothingChanges()
    {
        Battle battle = TestBattle.Draw("Sr.");
        BattleChooser chooser = new(battle, Pointing);

        Assert.Same(words.WriteChoice(battle, chooser, doneCount: 0), words.WriteChoice(battle, chooser, doneCount: 0));
    }

    [Fact]
    public void ATextThatIsMissingIsNamedWithItsFile()
    {
        Battle battle = new(TestBattle.Fighters, CreateFile(), BattleLevel.Hard);
        ShvlchckException mistake = Assert.Throws<ShvlchckException>(() => words.WriteTop(battle, isChoosingLevel: true));

        Assert.Contains("SHV29001", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("look.json", mistake.Message, StringComparison.Ordinal);
        Assert.Contains("hard", mistake.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(BattleRefusal.OutOfReach, "outOfReach")]
    [InlineData(BattleRefusal.IsOut, "isOut")]
    public void AKeyIsWrittenAsInTheFiles(BattleRefusal refusal, string key)
    {
        Assert.Equal(key, BattleWords.ToKey(refusal));
    }

    private static BattleFile CreateFile()
    {
        return new BattleFile { Aim = TestBattle.DriveOff, Legend = TestBattle.Legend, Rows = ["S.r"], Arrivals = [] };
    }
}
