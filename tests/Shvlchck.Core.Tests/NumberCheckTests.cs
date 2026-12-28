// 261228_code
// 261228_documentation
using System.Globalization;
using System.Numerics;

namespace Shvlchck.Core.Tests;

/// <summary>The check belongs to no library, because each compiles it into itself, so it is tested here once for all.</summary>
public sealed class NumberCheckTests
{
    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void WhatMustBeAboveZeroIsAnOrdinaryNumberAboveZero(float wrong)
    {
        NumberCheck.ThrowIfNotAboveZero(0.001f, "Size");

        AssertRange("Size must be an ordinary number above 0.", () => NumberCheck.ThrowIfNotAboveZero(wrong, "Size"));
    }

    [Theory]
    [InlineData(-0.001f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void WhatMustNotBeBelowZeroCanBeZeroAndCanGiveAdvice(float wrong)
    {
        NumberCheck.ThrowIfBelowZero(0f, "distance");

        AssertRange("distance must be an ordinary number of at least 0.", () => NumberCheck.ThrowIfBelowZero(wrong, "distance"));
        AssertRange(
            "distance must be an ordinary number of at least 0. Use MoveUp to go up.",
            () => NumberCheck.ThrowIfBelowZero(wrong, "distance", "Use MoveUp to go up."));
    }

    [Theory]
    [InlineData(-0.001f)]
    [InlineData(1.001f)]
    [InlineData(float.NaN)]
    public void APartIsFromNoneToAll(float wrong)
    {
        NumberCheck.ThrowIfNotPart(0f, "Share");
        NumberCheck.ThrowIfNotPart(1f, "Share");

        AssertRange("Share must be a number from 0 to 1.", () => NumberCheck.ThrowIfNotPart(wrong, "Share"));
    }

    [Theory]
    [InlineData(1.5f, "Width is 1.5, but it must be from 2 to 4.5.")]
    [InlineData(5f, "Width is 5, but it must be from 2 to 4.5.")]
    [InlineData(float.NaN, "Width is NaN, but it must be from 2 to 4.5.")]
    public void LimitsBelongToTheRangeAndTheMessageIsTheSameInEveryLanguage(float wrong, string message)
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

        try
        {
            NumberCheck.ThrowIfOutside(2f, 2f, 4.5f, "Width");
            NumberCheck.ThrowIfOutside(4.5f, 2f, 4.5f, "Width");

            AssertWrong(message, () => NumberCheck.ThrowIfOutside(wrong, 2f, 4.5f, "Width"));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    public void EveryPartOfAPlaceIsAnOrdinaryNumber(float wrong)
    {
        NumberCheck.ThrowIfNotFinite(-3f, "Turn");
        NumberCheck.ThrowIfNotFinite(new Vector2(-3f, 0f), "Place");
        NumberCheck.ThrowIfNotFinite(new Vector3(-3f, 0f, 7f), "Place");

        AssertWrong("it must be an ordinary number.", () => NumberCheck.ThrowIfNotFinite(wrong, "Turn"));
        Assert.All(
            [new Vector2(wrong, 0f), new Vector2(0f, wrong)],
            place => AssertWrong("both parts must be ordinary numbers.", () => NumberCheck.ThrowIfNotFinite(place, "Place")));
        Assert.All(
            [new Vector3(wrong, 0f, 0f), new Vector3(0f, wrong, 0f), new Vector3(0f, 0f, wrong)],
            place => AssertWrong("every part must be an ordinary number.", () => NumberCheck.ThrowIfNotFinite(place, "Place")));
    }

    [Fact]
    public void ADirectionPointsSomewhereAndARotationIsNotEmpty()
    {
        NumberCheck.ThrowIfNotDirection(new Vector3(0f, 0.01f, 0f), "Facing");
        NumberCheck.ThrowIfNotRotation(Quaternion.Identity, "Rotation");

        AssertWrong("does not point anywhere.", () => NumberCheck.ThrowIfNotDirection(Vector3.Zero, "Facing"));
        AssertWrong("does not point anywhere.", () => NumberCheck.ThrowIfNotDirection(new Vector3(float.NaN), "Facing"));
        AssertWrong("Use Quaternion.Identity for no rotation.", () => NumberCheck.ThrowIfNotRotation(default, "Rotation"));
    }

    private static void AssertRange(string message, Action check)
    {
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(check);
        Assert.StartsWith(message + " (Parameter", exception.Message, StringComparison.Ordinal);
    }

    private static void AssertWrong(string message, Action check)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(check);
        Assert.Contains(message, exception.Message, StringComparison.Ordinal);
    }
}
