// 261227_code
// 261227_documentation
using System.Globalization;
using Shvlchck.Games.TurnedEarth.Commanding;
using Shvlchck.Games.TurnedEarth.Files;
using Shvlchck.Games.TurnedEarth.Rules;

namespace Shvlchck.Games.TurnedEarth.Drawing;

/// <summary>Says in words what a press will do, exactly as the rules will do it.</summary>
internal static class OfferText
{
    public static string Describe(Commander commander, HudTexts texts)
    {
        Offer offer = commander.Offer;
        string text = offer.Kind switch
        {
            OfferKind.Choose => Fill(texts.Choose, ("who", GetName(commander, offer.Piece))),
            OfferKind.Go => DescribeWay(texts.Go, commander),
            OfferKind.Strike => DescribeStrike(commander, texts),
            OfferKind.EndTurn => Fill(texts.ConfirmEndOfTurn, ("count", commander.CountIdle())),
            _ => DescribeNothing(commander, texts),
        };

        return commander.Proposal?.Kind is OfferKind.Go or OfferKind.Strike ? $"{text} {texts.Confirm}" : text;
    }

    /// <summary>Replaces each name in braces by its value.</summary>
    public static string Fill(string text, params ReadOnlySpan<(string Name, object Value)> values)
    {
        foreach ((string name, object value) in values)
        {
            text = text.Replace($"{{{name}}}", Convert.ToString(value, CultureInfo.InvariantCulture), StringComparison.Ordinal);
        }

        return text;
    }

    private static string DescribeNothing(Commander commander, HudTexts texts)
    {
        if (commander.Chosen == Battle.Nobody)
        {
            return texts.ChooseSomebody;
        }

        bool canDoSomething = commander.Places.Count > 0 || commander.Targets.Count > 0;
        return Fill(canDoSomething ? texts.ChooseTile : texts.NothingLeft, ("who", GetName(commander, commander.Chosen)));
    }

    private static string DescribeWay(string text, Commander commander)
    {
        Offer offer = commander.Offer;
        return Fill(
            text,
            ("who", GetName(commander, offer.Piece)),
            ("steps", offer.Steps),
            ("mostSteps", commander.Battle.GetKind(offer.Piece).Steps));
    }

    private static string DescribeStrike(Commander commander, HudTexts texts)
    {
        Offer offer = commander.Offer;
        BlowResult blow = offer.Blow;
        (string Name, object Value) whom = ("whom", GetName(commander, offer.Target));
        List<string> sentences = [];

        if (offer.Steps > 0)
        {
            sentences.Add(DescribeWay(texts.GoFirst, commander));
        }

        sentences.Add(Fill(
            texts.Strike,
            ("who", GetName(commander, offer.Piece)),
            whom,
            ("strike", commander.Battle.GetKind(offer.Piece).Blow.Name),
            ("hearts", blow.Hearts),
            ("left", commander.Battle.GetPiece(offer.Target).Hearts)));

        if (blow.HeartsFromPush > 0)
        {
            sentences.Add(Fill(texts.PushedAgainst, whom, ("more", blow.HeartsFromPush)));
        }

        if (blow.PushedTo is not null)
        {
            sentences.Add(Fill(texts.Pushed, whom));
        }

        if (blow.IsOut)
        {
            sentences.Add(Fill(texts.Out, whom));
        }

        return string.Join(' ', sentences);
    }

    private static string GetName(Commander commander, int piece)
    {
        return commander.Battle.Setup.Pieces[piece].Name;
    }
}
