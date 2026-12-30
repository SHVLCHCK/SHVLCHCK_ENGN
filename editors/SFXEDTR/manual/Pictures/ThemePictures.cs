// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR.Manual;

/// <summary>The pictures of what the library has, theme by theme.</summary>
internal static class ThemePictures
{
    private const float Third = 0.5f;
    private const float Half = 0.7f;

    public static IReadOnlyList<ManualPicture> All { get; } =
    [
        Views("Fire", 3, Third, new("fire-and-blasts/candle", 90), new("fire-and-blasts/chimney-smoke", 240), new("fire-and-blasts/small-pop", 9),
            new("fire-and-blasts/plasma-blast", 22), new("fire-and-blasts/golden-willow", 150), new("fire-and-blasts/crackling-stars", 130)),
        ManualPicture.Moving("Training", RecordTraining),
        Views("Magic", 3, Third, new("magic-and-energy/steady-beam", 60), new("magic-and-energy/chain-lightning", 45), new("magic-and-energy/shield-honeycomb", 100),
            new("magic-and-energy/portal-ring", 90), new("magic-and-energy/large-circle", 100), new("magic-and-energy/frozen", 90)),
        ManualPicture.Moving("Breaking", RecordBreaking),
        Views("Rewards", 3, Third, new("rewards-and-signs/coin", 40), new("rewards-and-signs/opening-chest", 90), new("rewards-and-signs/level-up", 50)),
        Views("Whole-Picture", 3, Third, new("screen-and-scene-changes/old-tv", 60), new("screen-and-scene-changes/night-vision", 60),
            new("screen-and-scene-changes/frost-on-the-lens", 60)),
        ManualPicture.Moving("Scene-Change", RecordSceneChange),
        Views("Lamps", 3, Third, new("light-and-moods/street-lamp", 60), new("light-and-moods/stage-lights", 60), new("light-and-moods/neon-sign", 60)),
        Views("Blur", 3, Third, new("light-and-moods/sun-glare", 60), new("screen-and-scene-changes/toy-world", 60), new("fire-and-blasts/shock-wave", 16)),
        Views("Skies", 3, Third, new("weather-and-sky/clear-noon", 60), new("weather-and-sky/sunset", 60), new("weather-and-sky/rainbow", 60),
            new("weather-and-sky/northern-lights", 200), new("weather-and-sky/morning-mist", 60), new("weather-and-sky/beams-through-trees", 60)),
        ManualPicture.Moving("Roll-the-Ball", RecordBall),
        Views("Winds", 3, Third, new("weather-and-sky/gusts", 200), new("weather-and-sky/whirlwind", 200), new("weather-and-sky/sandstorm", 200)),
        Views("Weather", 3, Third, new("weather-and-sky/downpour", 500), new("weather-and-sky/hail", 400), new("weather-and-sky/blizzard", 500)),
        Views("Footprints", 3, Third, new("nature-and-ground/footprints-in-sand", 500), new("nature-and-ground/wheel-marks-in-mud", 300),
            new("nature-and-ground/trampled-grass", 500)),
        Views("Flat-Pond", 3, Third, new("water/calm-pond-2d", 300), new("weather-and-sky/soft-snow-2d", 900), new("nature-and-ground/green-slime-2d", 200)),
        Views("Flat-Styles", 3, Third, new("water/calm-pond-2d", 200, Style: ArtStyleName.PixelArt), new("water/calm-pond-2d", 200, Style: ArtStyleName.Realistic),
            new("water/calm-pond-2d", 200, Style: ArtStyleName.Cartoon)),
        Views("Water", 2, Half, new("water/mountain-lake", 120), new("water/stormy-sea", 200), new("water/rapids", 200), new("water/swimming-pool", 120)),
        Views("Materials", 3, Third, new("materials/gold", 60), new("materials/clear-glass", 60), new("materials/polished-wood", 60),
            new("materials/wet-stone", 60), new("materials/lava", 60), new("materials/paving", 60)),
        ManualPicture.Still("Sound", TakeSound),
        ManualPicture.Moving("Rooms", RecordRooms),
    ];

    private static ManualPicture Views(string name, int columns, float share, params Moment[] moments)
    {
        return ManualPicture.Still(name, studio => ManualPicture.ArrangeViews(studio, columns, share, moments));
    }

    private static IReadOnlyList<Shot> RecordTraining(Studio studio)
    {
        studio.Open("hits/heavy-axe");
        studio.PutMouseAway();
        studio.Hand.Play("press playAgain");
        return studio.Record(studio.ViewAboveNote, stepsPerPicture: 5, () => studio.Wait(150), share: 0.6f, showsMouse: false);
    }

    private static IReadOnlyList<Shot> RecordBreaking(Studio studio)
    {
        studio.Open("breaking-and-changing/shattering-glass");
        studio.PutMouseAway();
        studio.Hand.Play("press playAgain");
        return studio.Record(studio.ViewAboveNote, stepsPerPicture: 5, () => studio.Wait(150), share: 0.6f, showsMouse: false);
    }

    private static IReadOnlyList<Shot> RecordSceneChange(Studio studio)
    {
        studio.Open("screen-and-scene-changes/closing-circle");
        studio.PutMouseAway();
        studio.Hand.Play("press playAgain");
        return studio.Record(studio.ViewAboveNote, stepsPerPicture: 6, () => studio.Wait(240), share: 0.5f, showsMouse: false);
    }

    private static IReadOnlyList<Shot> RecordBall(Studio studio)
    {
        studio.Open("nature-and-ground/meadow");
        studio.Wait(30);
        return studio.Record(studio.ViewAboveNote, stepsPerPicture: 10, () =>
        {
            Vector3 ball = studio.Game.EffectPage.Stage.Meadow!.Ball.Position;
            ScreenSize size = new((int)studio.View.Width, (int)studio.View.Height);
            Vector2 place = new Vector2(studio.View.Left, studio.View.Top) + studio.Game.EffectPage.Stage.AimSpaceCamera().WorldToScreen(ball, size)!.Value;
            studio.Drag(place, place + new Vector2(-130f, 10f), steps: 60);
            studio.Wait(50);
        }, share: 0.45f);
    }

    private static Pixels TakeSound(Studio studio)
    {
        studio.Open("sounds/near-thunder");
        studio.Wait(200);
        return studio.Look().Cut(ScreenArea.FromSides(252f, 46f, 1280f, 562f));
    }

    private static IReadOnlyList<Shot> RecordRooms(Studio studio)
    {
        studio.Open("sounds/cave");
        studio.Wait(30);
        return studio.Record(studio.View, stepsPerPicture: 6, () =>
        {
            Vector2 head = studio.FindHandle(StagePoint.Second);
            Vector2 door = studio.View.Area(0.5f, 0.78f);
            studio.Drag(head, door, steps: 70);
            studio.Wait(20);
            studio.Drag(door, head, steps: 70);
            studio.Wait(20);
        }, share: 0.6f);
    }

    /// <summary>Gives a place in an area, as shares of its width and height.</summary>
    private static Vector2 Area(this ScreenArea area, float across, float down)
    {
        return new Vector2(area.Left + (area.Width * across), area.Top + (area.Height * down));
    }
}
