// 270101_code
// 270101_documentation
using Shvlchck.Core;
using Shvlchck.Walk.Results;
using Shvlchck.Walk.Walks;

namespace Shvlchck.Walk.Tests;

public sealed class VisitCheckTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("shvlchck-walk-").FullName;

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public void TheSameVisitIsGood()
    {
        Assert.Empty(VisitCheck.Check(TestVisits.Create(), TestVisits.CreateGood()).Problems);
    }

    [Fact]
    public void ABrokenButtonIsNamed()
    {
        CheckedVisit one = VisitCheck.Check(TestVisits.Create(mana: "5"), TestVisits.CreateGood());

        Assert.Equal(["After 'fireball (L)', mana is 5 instead of 3."], one.Problems);
    }

    /// <summary>Some buttons only change what is drawn, such as a splash in the water.</summary>
    [Fact]
    public void AButtonThatOnlyChangesThePictureIsNamedToo()
    {
        Visit visit = TestVisits.Create();
        TestVisits.Fill(visit.Deeds[1].Sketch, 0, 0, 40, 45, Color.Black);

        string problem = Assert.Single(VisitCheck.Check(visit, TestVisits.CreateGood()).Problems);

        Assert.StartsWith("After 'fireball (L)': The picture is different in 50", problem, StringComparison.Ordinal);
    }

    [Fact]
    public void AnotherButtonInTheWordsOfTheSpaceIsNamed()
    {
        CheckedVisit one = VisitCheck.Check(TestVisits.Create(action: "arrow"), TestVisits.CreateGood());

        Assert.Equal(["The person did 'arrow (L)' where they did 'fireball (L)' before."], one.Problems);
    }

    [Fact]
    public void AButtonThatIsNoLongerExplainedIsNamed()
    {
        Visit visit = TestVisits.Create();
        visit.Deeds.RemoveAt(1);

        Assert.Equal(
            ["The person did 'nothing' where they did 'fireball (L)' before."], VisitCheck.Check(visit, TestVisits.CreateGood()).Problems);
    }

    [Fact]
    public void AnotherPictureIsAProblem()
    {
        Visit visit = TestVisits.Create();
        TestVisits.Fill(visit.Picture!, 0, 0, 320, 180, Color.Black);

        Assert.StartsWith("The picture is different in 25", Assert.Single(VisitCheck.Check(visit, TestVisits.CreateGood()).Problems), StringComparison.Ordinal);
    }

    [Fact]
    public void SomebodyWhoGotLostHasOnlyThatProblem()
    {
        Visit visit = new(TestVisits.Garden);
        visit.Problems.Add("The map did not come within 180 steps.");

        Assert.Equal(visit.Problems, VisitCheck.Check(visit, TestVisits.CreateGood()).Problems);
    }

    [Fact]
    public void ANewStopHasToBeLookedAt()
    {
        Assert.Contains("--accept", Assert.Single(VisitCheck.Check(TestVisits.Create(), good: null).Problems), StringComparison.Ordinal);
    }

    [Fact]
    public void WhatIsAcceptedIsGoodTheNextTime()
    {
        GoodResults results = new(folder);
        Assert.Null(results.Find(TestVisits.Garden));

        results.Accept(TestVisits.Create());

        GoodResult? good = results.Find(TestVisits.Garden);
        Assert.NotNull(good);
        Assert.Equal(SmallPicture.Width, good.Picture.Width);
        Assert.Empty(VisitCheck.Check(TestVisits.Create(), good).Problems);
        Assert.NotEmpty(VisitCheck.Check(TestVisits.Create(mana: "5"), good).Problems);
        Assert.Equal(["go in", "fireball (L)"], good.Deeds.Select(deed => deed.ToString()));
    }
}
