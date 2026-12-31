// 261230_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>The pictures of the pages of the editor: the library, an effect, saving, scenes and games.</summary>
internal static class EditorPictures
{
    private const string Blast = "fire-and-blasts/big-blast";
    private const string Campfire = "fire-and-blasts/campfire";
    private const string StreetLamp = "light-and-moods/street-lamp";

    public static IReadOnlyList<ManualPicture> All { get; } =
    [
        ManualPicture.Still("Window", TakeWindow),
        ManualPicture.Moving("First-Click", RecordFirstClick),
        ManualPicture.Moving("First-Slider", RecordFirstSlider),
        ManualPicture.Still("Library", TakeLibrary),
        ManualPicture.Moving("Library-Search", RecordSearch),
        ManualPicture.Still("Sounds-Page", TakeSoundsPage),
        ManualPicture.Still("Versions", TakeVersions),
        ManualPicture.Still("Below-the-View", TakeBelowView),
        ManualPicture.Moving("Slow-Motion", RecordSlowMotion),
        ManualPicture.Moving("New-Chance", RecordNewChance),
        ManualPicture.Still("Styles", TakeStyles),
        ManualPicture.Still("Backdrops", TakeBackdrops),
        ManualPicture.Moving("Handles", RecordHandles),
        ManualPicture.Moving("Second-Point", RecordSecondPoint),
        ManualPicture.Still("Simple", TakeSimple),
        ManualPicture.Still("Color-Field", TakeColorField),
        ManualPicture.Still("Set-Up-This-Page", TakeSetUp),
        ManualPicture.Still("Variations", TakeVariations),
        ManualPicture.Moving("Pick-a-Variation", RecordVariations),
        ManualPicture.Still("Saving", TakeSaving),
        ManualPicture.Moving("See-Saved", RecordSeeSaved),
        ManualPicture.Still("New-Effect", TakeNewEffect),
        ManualPicture.Still("Closing", TakeClosing),
        ManualPicture.Still("Copy-into-a-Game", TakeCopy),
        ManualPicture.Still("Scenes-Page", TakeScenesPage),
        ManualPicture.Still("Scenes", TakeScenes),
        ManualPicture.Still("Tour", TakeTour),
        ManualPicture.Still("Try-the-Controls", TakeControls),
    ];

    private static ScreenArea BelowTabs => ScreenArea.FromSides(0f, 46f, 1280f, 720f);

    private static ScreenArea ViewAndControls => ScreenArea.FromSides(252f, 46f, 1280f, 720f);

    private static ScreenArea LeftSide => ScreenArea.FromSides(0f, 46f, 252f, 420f);

    private static ScreenArea RightSide => ScreenArea.FromSides(880f, 46f, 1280f, 536f);

    private static ScreenArea SavingArea => ScreenArea.FromSides(880f, 536f, 1280f, 662f);

    private static Pixels TakeWindow(Studio studio)
    {
        studio.Open(Blast);
        ScreenArea play = studio.Find("Play (F3)", "Moves");
        studio.PutMouseAway();
        studio.PlayAgain(26);
        return studio.Look()
            .Mark(new ScreenArea(15f, 8f, 425f, 30f))
            .Mark(ScreenArea.FromSides(12f, 60f, 238f, 404f))
            .Mark(Sheet.Widen(studio.View, -6f))
            .Mark(play)
            .Mark(ScreenArea.FromSides(890f, 60f, 1258f, 526f))
            .Mark(ScreenArea.FromSides(890f, 552f, 1258f, 652f))
            .Cut(Studio.Window);
    }

    private static IReadOnlyList<Shot> RecordFirstClick(Studio studio)
    {
        studio.LetCardsAppear();
        return studio.Record(Studio.Window, stepsPerPicture: 6, () =>
        {
            Vector2 card = studio.Game.Screen.FindControl("Fire")!.Value.Area.Center;
            studio.Hand.MoveTo(card);
            studio.Wait(50);
            studio.Hand.ClickAt(card);
            studio.Wait(150);
        }, share: 0.5f);
    }

    private static IReadOnlyList<Shot> RecordFirstSlider(Studio studio)
    {
        studio.Open(Campfire);
        studio.Wait(120);
        ScreenArea slider = studio.Find("Size");
        return studio.Record(ViewAndControls, stepsPerPicture: 6, () =>
        {
            Vector2 middle = new(slider.Left + (slider.Width * 0.31f), slider.Center.Y);
            studio.Drag(middle, middle + new Vector2(36f, 0f), steps: 50);
            studio.Wait(50);
            studio.Drag(middle + new Vector2(36f, 0f), middle - new Vector2(18f, 0f), steps: 50);
            studio.Wait(50);
        }, share: 0.55f);
    }

    private static Pixels TakeLibrary(Studio studio)
    {
        studio.LetCardsAppear();
        ScreenArea card = studio.Find("Explosions");
        ScreenArea search = studio.Find("search");
        ScreenArea themes = studio.Find("themes");
        ScreenArea newEffect = studio.Find("New effect");
        studio.PutMouseAway();
        return studio.Look()
            .Mark(search)
            .Mark(themes)
            .Mark(ScreenArea.FromSides(12f, 474f, 232f, 716f))
            .Mark(card)
            .Mark(newEffect)
            .Cut(BelowTabs);
    }

    private static IReadOnlyList<Shot> RecordSearch(Studio studio)
    {
        studio.LetCardsAppear();
        return studio.Record(BelowTabs, stepsPerPicture: 6, () =>
        {
            studio.Hand.Click("search");

            foreach (char letter in "rocket")
            {
                studio.Hand.Play($"type \"{letter}\"\nwait 9 steps");
            }

            studio.Wait(110);
        }, share: 0.5f);
    }

    private static Pixels TakeSoundsPage(Studio studio)
    {
        studio.GoTo(EditorPage.Sounds);
        studio.LetCardsAppear();
        ScreenArea card = studio.Find("Rain that is heard");
        ScreenArea search = studio.Find("search");
        ScreenArea newSound = studio.Find("New sound");
        ScreenArea sound = studio.Find("Sound");
        studio.PutMouseAway();
        return studio.Look()
            .Mark(search)
            .Mark(card)
            .Mark(newSound)
            .Mark(sound)
            .Cut(Studio.Window);
    }

    private static Pixels TakeVersions(Studio studio)
    {
        studio.Open(Blast);
        return studio.LookAt(null, "version list", "Favorite").Cut(LeftSide with { Height = 220f });
    }

    private static Pixels TakeBelowView(Studio studio)
    {
        studio.Open(Blast);
        ScreenArea buttons = studio.Find("Play (F3)", "Repeat");
        ScreenArea switches = studio.Find("Each time new", "Vibration");
        ScreenArea choices = studio.Find("Backdrop", "Moves");
        studio.PutMouseAway();
        return studio.Look()
            .Mark(buttons)
            .Mark(switches)
            .Mark(Studio.AddLabel(choices))
            .Cut(ScreenArea.FromSides(256f, 562f, 874f, 720f));
    }

    private static IReadOnlyList<Shot> RecordSlowMotion(Studio studio)
    {
        studio.Open(Blast);
        studio.Hand.Click("Repeat");
        studio.Hand.Click("Slow motion");
        studio.PutMouseAway();
        studio.Hand.Play("press playAgain");
        return studio.Record(studio.ViewAboveNote, stepsPerPicture: 6, () => studio.Wait(280), share: 0.6f, showsMouse: false);
    }

    private static IReadOnlyList<Shot> RecordNewChance(Studio studio)
    {
        studio.Open("fire-and-blasts/golden-willow");
        ScreenArea area = ScreenArea.FromSides(258f, 46f, 872f, 616f);
        studio.Hand.MoveTo(studio.Find("New chance").Center);
        return studio.Record(area, stepsPerPicture: 6, () =>
        {
            for (int time = 0; time < 2; time++)
            {
                studio.Hand.Play("hold press for 4 steps");
                studio.Wait(150);
            }
        }, share: 0.6f);
    }

    private static Pixels TakeStyles(Studio studio)
    {
        return ManualPicture.ArrangeViews(
            studio, 3, 0.5f,
            new Moment(Campfire, 150, Style: ArtStyleName.Realistic),
            new Moment(Campfire, 150, Style: ArtStyleName.Cartoon),
            new Moment(Campfire, 150, BackdropKind.Place, ArtStyleName.PixelArt));
    }

    private static Pixels TakeBackdrops(Studio studio)
    {
        return ManualPicture.ArrangeViews(
            studio, 3, 0.5f,
            [.. EffectStage.FindBackdrops(studio.Game.Library.Find($"effects/{Campfire}.json")!.File).Take(6).Select(backdrop => new Moment(Campfire, 150, backdrop))]);
    }

    private static IReadOnlyList<Shot> RecordHandles(Studio studio)
    {
        studio.Open(StreetLamp);
        studio.Wait(60);
        Vector2 raiser = new(0f, RaiserDistance);
        return studio.Record(studio.ViewAboveNote, stepsPerPicture: 6, () =>
        {
            Vector2 start = studio.FindHandle(StagePoint.Place);
            studio.Drag(start, start + new Vector2(120f, 60f), steps: 50);
            studio.Wait(20);
            Vector2 now = studio.FindHandle(StagePoint.Place);
            studio.Drag(now - raiser, now - raiser - new Vector2(0f, 40f), steps: 40);
            studio.Wait(30);
        }, share: 0.6f);
    }

    /// <summary>How far above a handle the small one is that raises it.</summary>
    private const float RaiserDistance = 46f;

    private static IReadOnlyList<Shot> RecordSecondPoint(Studio studio)
    {
        studio.Open(Campfire);
        studio.ChooseBackdrop(BackdropKind.Place);
        studio.Hand.Choose("Moves", (int)EffectPathKind.ThereAndBack);
        studio.Wait(30);
        return studio.Record(studio.ViewAboveNote, stepsPerPicture: 6, () =>
        {
            Vector2 start = studio.FindHandle(StagePoint.Second);
            studio.Drag(start, start + new Vector2(-70f, -70f), steps: 40);
            studio.Wait(120);
        }, share: 0.6f);
    }

    private static Pixels TakeSimple(Studio studio)
    {
        studio.Open(Blast);
        ScreenArea tabs = studio.Find("control pages") with { Width = 228f };
        return studio.Look()
            .Mark(tabs)
            .Mark(studio.Find("Size", "Strength number") with { Left = 894f, Width = 362f })
            .Mark(studio.Find("Fireball", "Smoke number") with { Left = 894f, Width = 362f })
            .Cut(RightSide);
    }

    private static Pixels TakeColorField(Studio studio)
    {
        studio.Open(Campfire);
        studio.Hand.Click("Flame");
        studio.Hand.Play("move mouse to 640 640\nwait 4 steps");
        return studio.Look().Cut(ScreenArea.FromSides(560f, 46f, 1280f, 720f));
    }

    private static Pixels TakeSetUp(Studio studio)
    {
        studio.Open(Blast);
        studio.Hand.Click("Set up this page");
        studio.Hand.Play("move mouse to 1230 400\nturn wheel up 100\nwait 20 steps\nturn wheel down 2\nwait 20 steps");
        studio.PutMouseAway();
        return studio.Look().Cut(RightSide);
    }

    private static Pixels TakeVariations(Studio studio)
    {
        studio.Open(Blast);
        studio.Hand.GoTo(EditingWay.Variations);
        ScreenArea nine = studio.Find("Variation 1", "Variation 9");
        ScreenArea others = studio.Find("Nine others");
        ScreenArea much = studio.Find("How much", "How much number") with { Left = 894f, Width = 362f };
        ScreenArea kinds = studio.Find("Numbers", "Colors");
        ScreenArea kept = studio.Find("Light", "Star") with { Width = 200f };
        studio.PutMouseAway();
        studio.PlayAgain(24);
        return studio.Look().Mark(nine).Mark(others).Mark(much).Mark(kinds).Mark(kept).Cut(ViewAndControls);
    }

    private static IReadOnlyList<Shot> RecordVariations(Studio studio)
    {
        studio.Open("magic-and-energy/simple-circle");
        studio.Hand.GoTo(EditingWay.Variations);
        studio.Wait(90);
        return studio.Record(studio.View, stepsPerPicture: 6, () =>
        {
            studio.Hand.Click("Variation 5");
            studio.Wait(80);
            studio.Hand.Click("Variation 3");
            studio.Wait(80);
        }, share: 0.6f);
    }

    private static Pixels TakeSaving(Studio studio)
    {
        studio.Open(Campfire);
        studio.Hand.Type("Size number", "1.4");
        return studio.LookAt(60, "Undo", "See saved (F2)", "Save", "Save as a new one").Cut(SavingArea);
    }

    private static IReadOnlyList<Shot> RecordSeeSaved(Studio studio)
    {
        studio.Open(Campfire);
        studio.Hand.Type("Size number", "1.6");
        studio.Hand.SetColor("Flame", "#3c8cff");
        studio.Wait(150);
        return studio.Record(ViewAndControls, stepsPerPicture: 6, () =>
        {
            studio.Hand.Click("See saved (F2)");
            studio.Wait(60);
            studio.Hand.ClickAt(studio.Hand.Mouse);
            studio.Wait(70);
        }, share: 0.5f);
    }

    private static Pixels TakeNewEffect(Studio studio)
    {
        studio.Hand.Click("New effect");
        studio.Hand.Type("Name", "Dragon sneeze");
        return studio.LookAt(null, "Name", "Begin with", "Kind", "ready parts", "Theme", "Card", "Make it").Cut(BelowTabs);
    }

    private static Pixels TakeClosing(Studio studio)
    {
        studio.Open(Campfire);
        studio.Hand.Type("Size number", "1.4");
        studio.PutMouseAway();
        studio.Hand.Play("ask to close\nwait 4 steps");
        return studio.Look().Cut(ScreenArea.FromSides(300f, 220f, 980f, 500f));
    }

    private static Pixels TakeCopy(Studio studio)
    {
        studio.Open(Blast);
        ScreenArea game = Studio.AddLabel(studio.Find("Game"));
        ScreenArea other = studio.Find("Another folder");
        studio.PutMouseAway();
        return studio.Look().Mark(game).Mark(other).Cut(ScreenArea.FromSides(0f, 275f, 252f, 440f));
    }

    private static Pixels TakeScenesPage(Studio studio)
    {
        studio.GoTo(EditorPage.Scenes);
        studio.Hand.Click("Night of fireworks##scene 2");
        studio.PutMouseAway();
        ScreenArea scenes = studio.Find("Storm at the lake##scene 0", "Cave with a torch##scene 3") with { Width = 372f };
        ScreenArea play = studio.Find("From the beginning", "Play the tour");
        ScreenArea effects = studio.Find("Finale##in scene effects/fire-and-blasts/finale.json", "Lantern##in scene effects/light-and-moods/lantern.json");
        ScreenArea switches = studio.Find("Calm##scene", "Vibration##scene");
        studio.PutMouseAway();
        studio.Game.ScenesPage.Choose(2);
        studio.Wait(260);
        return studio.Look().Mark(scenes).Mark(play).Mark(effects).Mark(switches).Cut(BelowTabs);
    }

    private static Pixels TakeScenes(Studio studio)
    {
        studio.GoTo(EditorPage.Scenes);
        List<Pixels> scenes = [];

        foreach (int steps in (ReadOnlySpan<int>)[400, 400, 260, 300])
        {
            studio.Game.ScenesPage.Choose(scenes.Count);
            studio.Wait(steps);
            scenes.Add(studio.Look().Cut(studio.View).Shrink(0.55f));
        }

        return Sheet.Arrange(scenes, columns: 2);
    }

    private static Pixels TakeTour(Studio studio)
    {
        studio.GoTo(EditorPage.Scenes);
        studio.Hand.Click("Play the tour");
        studio.Wait(200);
        return studio.Look().Cut(Studio.Window).Shrink(0.75f);
    }

    private static Pixels TakeControls(Studio studio)
    {
        studio.GoTo(EditorPage.Controls);
        return studio.Look().Cut(BelowTabs).Shrink(0.75f);
    }
}
