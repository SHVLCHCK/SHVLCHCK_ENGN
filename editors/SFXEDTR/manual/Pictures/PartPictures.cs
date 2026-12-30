// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>The pictures of the parts of an effect, their values, the timeline and curves.</summary>
internal static class PartPictures
{
    private const string Blast = "fire-and-blasts/big-blast";
    private const string Campfire = "fire-and-blasts/campfire";
    private const string Rocket = "fire-and-blasts/colored-ball";

    /// <summary>The line "A ready part" in the choice of what a new effect begins with.</summary>
    private const int ReadyPart = 0;

    public static IReadOnlyList<ManualPicture> All { get; } =
    [
        ManualPicture.Still("Parts", TakeParts),
        ManualPicture.Still("Kinds-of-Parts", TakeKinds),
        ManualPicture.Still("Add-a-Part", TakeAddPart),
        ManualPicture.Moving("Show-Alone", RecordShowAlone),
        ManualPicture.Still("One-Number", TakeNumber),
        ManualPicture.Still("Begins", TakeBegins),
        ManualPicture.Still("Bursts", TakeBursts),
        ManualPicture.Still("Bands", TakeBands),
        ManualPicture.Still("Patterns", TakePatterns),
        ManualPicture.Still("Timeline", TakeTimeline),
        ManualPicture.Moving("Move-through-Time", RecordTime),
        ManualPicture.Moving("Drag-a-Bar", RecordBar),
        ManualPicture.Still("Curve", TakeCurve),
        ManualPicture.Moving("Draw-a-Curve", RecordCurve),
    ];

    private static ScreenArea LeftSide => ScreenArea.FromSides(0f, 46f, 252f, 720f);

    private static ScreenArea RightSide => ScreenArea.FromSides(880f, 46f, 1280f, 536f);

    private static ScreenArea BelowTabs => ScreenArea.FromSides(0f, 46f, 1280f, 720f);

    private static ScreenArea ViewAndTimeline => ScreenArea.FromSides(244f, 46f, 874f, 570f);

    private static ScreenArea ViewAndControls => ScreenArea.FromSides(252f, 46f, 1280f, 562f);

    private static void OpenParts(Studio studio, string effect, string part)
    {
        studio.Open(effect);
        studio.Hand.GoTo(EditingWay.Parts);
        studio.PickPart(part);
    }

    private static Pixels TakeParts(Studio studio)
    {
        OpenParts(studio, Blast, "fireball");
        ScreenArea list = studio.Find("part list");
        ScreenArea buttons = studio.Find("Copy part", "Delete", "Show alone");
        ScreenArea add = studio.Find("Add a part");
        ScreenArea time = studio.Find("time line", "bars");
        studio.PutMouseAway();
        studio.PlayAgain(24);
        return studio.Look().Mark(list).Mark(buttons).Mark(add).Mark(time).Mark(ScreenArea.FromSides(890f, 178f, 1258f, 526f)).Cut(BelowTabs);
    }

    /// <summary>Shows one ready part of each kind that can be seen, in the order of the list of kinds.</summary>
    private static Pixels TakeKinds(Studio studio)
    {
        (string Part, int Steps)[] parts =
        [
            ("Sparks", 16), ("Fire", 90), ("Splinters of wood", 16), ("Sparks with tails", 20), ("Magic circle", 60), ("Lightning", 6), ("Steady lamp", 30),
            ("Ring of air", 12), ("Number", 24), ("Cracked ground", 40),
        ];
        List<Pixels> pictures = [];

        foreach ((string part, int steps) in parts)
        {
            // Each one begins in an editor of its own, so that nothing asks about unsaved changes.
            using Studio own = new();
            own.Hand.MakeEffect("Example", ReadyPart, part);
            
            if (part == "Steady lamp")
            {
                own.ChooseBackdrop(BackdropKind.Night);
            }

            own.PutMouseAway();
            own.PlayAgain(steps);
            pictures.Add(own.Look().Cut(FindMiddle(own.View)));
        }

        return Sheet.Arrange(pictures, columns: 5);
    }

    /// <summary>Gives the part of the view in which a new effect is.</summary>
    private static ScreenArea FindMiddle(ScreenArea view)
    {
        const float Width = 240f;
        const float Height = 190f;
        return new ScreenArea(view.Center.X - (Width / 2f), view.Center.Y - (Height * 0.42f), Width, Height);
    }

    private static Pixels TakeAddPart(Studio studio)
    {
        OpenParts(studio, Blast, "smoke");
        studio.Hand.Click("Add a part");
        studio.Hand.Choose("Kind", PartKind.Find("shape").Order);
        studio.Hand.Pick("ready parts", studio.Hand.FindReadyPart("Magic circle"));
        return studio.LookAt(null, "Kind", "ready parts", "Add it").Cut(LeftSide);
    }

    private static IReadOnlyList<Shot> RecordShowAlone(Studio studio)
    {
        OpenParts(studio, Blast, "fireball");
        studio.Hand.Click("Repeat");
        return studio.Record(ScreenArea.FromSides(0f, 46f, 874f, 636f), stepsPerPicture: 6, () =>
        {
            studio.PlayAgain(70);
            studio.Hand.Click("Show alone");
            studio.PlayAgain(110);
        }, share: 0.55f);
    }

    private static Pixels TakeNumber(Studio studio)
    {
        OpenParts(studio, Blast, "fireball");
        studio.Hand.Click("Size");
        studio.Find("Keep it in variations");
        studio.Hand.Play("move mouse to 1230 400\nturn wheel up 1\nwait 30 steps");
        return studio.LookAt(24, "It is", "Over time", "Curve", "Control", "Keep it in variations").Cut(RightSide);
    }

    private static Pixels TakeBegins(Studio studio)
    {
        OpenParts(studio, Blast, "smoke");
        return studio.LookAt(40, "Begins", "##smoke.start from", "They come").Cut(RightSide);
    }

    private static Pixels TakeBursts(Studio studio)
    {
        OpenParts(studio, Rocket, "rocket");
        studio.Hand.Click("Show everything");
        studio.Hand.Play("move mouse to 1100 400\nturn wheel down 60\nwait 30 steps");
        return studio.LookAt(null, "Another part").Cut(RightSide);
    }

    private static Pixels TakeBands(Studio studio)
    {
        OpenParts(studio, Blast, "streaks");
        return studio.LookAt(24, "Behind").Cut(ViewAndControls);
    }

    private static Pixels TakePatterns(Studio studio)
    {
        OpenParts(studio, "magic-and-energy/large-circle", FindPartWithPattern(studio, "magic-and-energy/large-circle"));
        studio.Hand.Click(studio.Game.Screen.FindControl("Pattern##picture") is null ? "Pattern" : "Pattern##picture");
        studio.PutMouseAway();
        return studio.Look().Cut(ViewAndControls with { Height = 674f });
    }

    private static string FindPartWithPattern(Studio studio, string effect)
    {
        studio.Open(effect);
        return studio.Hand.File.Parts!.OfType<ShapePart>().First(part => part.Pattern is not null).Id;
    }

    private static Pixels TakeTimeline(Studio studio)
    {
        OpenParts(studio, Campfire, "flames");
        ScreenArea seconds = studio.Find("time line");
        ScreenArea bars = studio.Find("bars");
        studio.PutMouseAway();
        studio.PlayAgain(150);
        return studio.Look().Mark(seconds).Mark(bars).Cut(ViewAndTimeline);
    }

    private static IReadOnlyList<Shot> RecordTime(Studio studio)
    {
        OpenParts(studio, Blast, "fireball");
        studio.PlayAgain(20);
        return studio.Record(ViewAndTimeline, stepsPerPicture: 6, () =>
        {
            TimeScale scale = studio.Game.EffectPage.Timeline.Scale;
            float height = studio.Find("time line").Center.Y;
            Vector2 early = new(scale.FindPlace(0.05f), height);
            studio.Drag(early, new Vector2(scale.FindPlace(1.2f), height), steps: 110);
            studio.Wait(20);
        }, share: 0.6f);
    }

    private static IReadOnlyList<Shot> RecordBar(Studio studio)
    {
        OpenParts(studio, "hits/flying-soil", "dust");
        return studio.Record(ViewAndTimeline, stepsPerPicture: 6, () =>
        {
            studio.DragBar("dust", TimelineGrip.Bar, 0.4f);
            studio.Wait(20);
            studio.DragBar("dust", TimelineGrip.End, 0.4f);
            studio.Wait(40);
        }, share: 0.6f);
    }

    private static Pixels TakeCurve(Studio studio)
    {
        OpenParts(studio, Campfire, "flames");
        studio.Hand.Click("Size");
        studio.Hand.Click("Curve");
        studio.Hand.Play("move mouse to 1230 400\nturn wheel down 3\nwait 30 steps");
        return studio.LookAt(150, "Curve", "When##curve", "Times##curve", "Add a point", "Remove it").Cut(RightSide);
    }

    private static IReadOnlyList<Shot> RecordCurve(Studio studio)
    {
        OpenParts(studio, "fire-and-blasts/small-pop", "ring");
        studio.Hand.Click("Size");
        studio.Hand.Choose("Over time", LibraryValues.UsualCurves.Count + 1);
        studio.Wait(20);
        return studio.Record(ViewAndControls, stepsPerPicture: 6, () =>
        {
            ScreenArea curve = studio.Game.EffectPage.Controls.CurvePicture;
            Vector2 middle = new(curve.Center.X, curve.Top + (curve.Height * 0.1f));
            studio.Drag(middle, middle + new Vector2(0f, curve.Height * 0.75f), steps: 45);
            studio.Wait(50);
            studio.Drag(middle + new Vector2(0f, curve.Height * 0.75f), new Vector2(curve.Left + (curve.Width * 0.25f), curve.Top + (curve.Height * 0.05f)), steps: 45);
            studio.Wait(60);
        }, share: 0.55f);
    }
}
