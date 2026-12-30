// 261230_code
// 261230_documentation
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <content>Which backdrops an effect can be seen in front of, and which one is best.</content>
internal sealed partial class EffectStage
{
    /// <summary>Gives the backdrops in front of which an effect can be seen, with the best one first.</summary>
    public static IReadOnlyList<BackdropKind> FindBackdrops(EffectFile file)
    {
        if (file.IsOnlyHeard)
        {
            // Only a sound has tones of its own. What moves is heard best where it moves.
            return file.Sound is null ? [BackdropKind.Rooms]
                : file.Movement is not null ? [BackdropKind.Rooms, BackdropKind.Tones] : [BackdropKind.Tones, BackdropKind.Rooms];
        }

        if (TrainingScene.IsFor(file) || DuelScene.IsFor(file))
        {
            return FindTrainingBackdrops(file);
        }

        if (BrickScene.IsFor(file))
        {
            return FindBrickBackdrops(file);
        }

        if (ShopScene.IsFor(file))
        {
            return FindShopBackdrops(file);
        }

        if (IsForPond(file))
        {
            return file.Views.Contains(EffectWorld.Space) ? [BackdropKind.Pond, .. FindBackdrops(file with { Views = [EffectWorld.Space] })] : [BackdropKind.Pond];
        }

        if (file.Marks is not null)
        {
            return FindBackdropsForMarks(file);
        }

        if (file.Sky is not null)
        {
            return FindSkyBackdrops(file.Sky, file.Spot);
        }

        if (file.Weather is not null)
        {
            return FindWeatherBackdrops(file.Spot);
        }

        if (file.Water is not null || IsWaterSpot(file.Spot))
        {
            return FindWaterBackdrops(file);
        }

        if (file.Material is not null)
        {
            return FindMaterialBackdrops(file);
        }

        if (file.Wind is not null || file.Grass is not null || file.Spot == EffectSpot.Meadow)
        {
            // Sand would be strange above green grass, and grass is hard to see where hardly any grows.
            return file.Wind?.Haze is not null ? [BackdropKind.DryPlain, BackdropKind.Meadow]
                : file.Grass is not null ? [BackdropKind.Meadow] : [BackdropKind.Meadow, BackdropKind.DryPlain];
        }

        // Nobody sees a plain wall bend, or what happens to a picture of it.
        IEnumerable<BackdropKind> walls = Bends(file) || file.Screen is not null || file.Change is not null ? [] : [BackdropKind.Dark, BackdropKind.Bright];
        IEnumerable<BackdropKind> flat = file.Views.Contains(EffectWorld.Flat) ? [.. walls, BackdropKind.Place] : [];
        IEnumerable<BackdropKind> deep = file.Views.Contains(EffectWorld.Space)
            ? [BackdropKind.Floor, BackdropKind.Workshop, BackdropKind.LowSun, BackdropKind.ToyWorld, BackdropKind.Street, BackdropKind.Stage,
                BackdropKind.Night, BackdropKind.Yard, BackdropKind.Ruins, BackdropKind.DustyRoom]
            : [];

        // The figure is so near that an effect in the middle would be hidden or behind the camera.
        IEnumerable<BackdropKind> near = file.Blur is null ? [] : [BackdropKind.CloseUp];
        BackdropKind best = FindBestBackdrop(file);
        BackdropKind[] fitting = [.. flat, .. deep, .. near];
        return [.. fitting.Where(kind => kind == best), .. fitting.Where(kind => kind != best)];
    }

    /// <summary>Whether it is something that only the pond shows in a flat view.</summary>
    private static bool IsForPond(EffectFile file)
    {
        return file.Views.Contains(EffectWorld.Flat) && file is { Water: not null } or { Weather: not null } or { Slime: not null } or { Jelly: not null };
    }

    /// <summary>Gives the places in which somebody walks and whose ground can show it.</summary>
    private static IReadOnlyList<BackdropKind> FindBackdropsForMarks(EffectFile file)
    {
        return file.Weather is not null ? [BackdropKind.SnowField, BackdropKind.Meadow]
            : file.Grass is not null ? [BackdropKind.Meadow]
            : file.Sky is not null ? [BackdropKind.Clearing, BackdropKind.Meadow]
            : [BackdropKind.Ground];
    }

    /// <summary>Gives the places with a small shelter, below which it stays dry.</summary>
    private static IReadOnlyList<BackdropKind> FindWeatherBackdrops(EffectSpot? spot)
    {
        BackdropKind best = spot switch
        {
            EffectSpot.Meadow => BackdropKind.Meadow,
            EffectSpot.Lake => BackdropKind.Lake,
            _ => BackdropKind.Street,
        };
        BackdropKind[] fitting = [BackdropKind.Street, BackdropKind.Lake, BackdropKind.Meadow, BackdropKind.SnowField];
        return [best, .. fitting.Where(kind => kind != best)];
    }

    /// <summary>Waves are only on a sea, and only a river flows. What falls into water can do so anywhere.</summary>
    private static IReadOnlyList<BackdropKind> FindWaterBackdrops(EffectFile file)
    {
        if (file.Water?.WaveHeight is not null)
        {
            return [BackdropKind.Sea];
        }

        if (file.Water?.FlowSpeed is not null || file.Spot == EffectSpot.Waterfall)
        {
            return [BackdropKind.River];
        }

        BackdropKind best = file.Spot switch
        {
            EffectSpot.Puddles => BackdropKind.Puddles,
            EffectSpot.Pool => BackdropKind.Pool,
            EffectSpot.Sea when file.Water is null => BackdropKind.Sea,
            EffectSpot.River when file.Water is null => BackdropKind.River,
            _ => BackdropKind.Lake,
        };
        BackdropKind[] moving = file.Water is null ? [BackdropKind.Sea, BackdropKind.River] : [];
        BackdropKind[] flat = file.Views.Contains(EffectWorld.Flat) ? [BackdropKind.Dark, BackdropKind.Bright, BackdropKind.Place] : [];
        BackdropKind[] waters = [BackdropKind.Lake, BackdropKind.Pool, BackdropKind.Puddles, .. moving, .. flat];
        return [best, .. waters.Where(kind => kind != best)];
    }

    /// <summary>A sky is seen best above water, beams of light below trees, and dust in a room.</summary>
    private static IReadOnlyList<BackdropKind> FindSkyBackdrops(SkyValues sky, EffectSpot? spot)
    {
        BackdropKind best = sky switch
        {
            _ when spot == EffectSpot.Sea => BackdropKind.Sea,
            { BeamDust: > 0f } => BackdropKind.DustyRoom,
            { Sunbeams: not null } => BackdropKind.Clearing,
            { IsPainted: true } => BackdropKind.Lake,
            _ => BackdropKind.LowSun,
        };
        BackdropKind[] fitting =
        [
            BackdropKind.Lake, BackdropKind.Sea, BackdropKind.Clearing, BackdropKind.DustyRoom, BackdropKind.LowSun, BackdropKind.ToyWorld,
            BackdropKind.Yard, BackdropKind.Ruins, BackdropKind.Ground, BackdropKind.Meadow,
        ];
        return [best, .. fitting.Where(kind => kind != best)];
    }

    /// <summary>Nothing is below a floor of glass, so glass is only on the bench.</summary>
    private static IReadOnlyList<BackdropKind> FindMaterialBackdrops(EffectFile file)
    {
        BackdropKind[] benches = [BackdropKind.Workbench, BackdropKind.WorkbenchLamp, BackdropKind.WorkbenchNight];
        return file.Material!.Clearness > 0f ? benches
            : file.Spot == EffectSpot.Floor ? [BackdropKind.Ground, .. benches]
            : [.. benches, BackdropKind.Ground];
    }

    private static bool IsWaterSpot(EffectSpot? spot)
    {
        return spot is EffectSpot.Lake or EffectSpot.Pool or EffectSpot.Puddles or EffectSpot.Sea or EffectSpot.River or EffectSpot.Waterfall;
    }

    private static IReadOnlyList<BackdropKind> FindBrickBackdrops(EffectFile file)
    {
        BackdropKind[] flat = file.Views.Contains(EffectWorld.Flat) ? [BackdropKind.Dark, BackdropKind.Bright, BackdropKind.Place] : [];
        BackdropKind[] deep = file.Views.Contains(EffectWorld.Space) ? [BackdropKind.Bricks, BackdropKind.Yard, BackdropKind.Floor] : [];
        return file.Style == ArtStyleName.PixelArt ? [.. flat, .. deep] : [.. deep, .. flat];
    }

    private static IReadOnlyList<BackdropKind> FindShopBackdrops(EffectFile file)
    {
        BackdropKind[] flat = file.Views.Contains(EffectWorld.Flat) ? [BackdropKind.Shop, BackdropKind.Dark, BackdropKind.Bright] : [];
        BackdropKind[] deep = file.Views.Contains(EffectWorld.Space) ? [BackdropKind.ShopRoom, BackdropKind.Floor] : [];
        return [.. flat, .. deep];
    }

    /// <summary>Gives the places with enough room for a figure and a post.</summary>
    private static IReadOnlyList<BackdropKind> FindTrainingBackdrops(EffectFile file)
    {
        // By day, everything would be seen, and not only what is in the light of a lamp.
        if (file.Spot == EffectSpot.Figure && (file.Parts?.Any(part => part is LookPart { Form: LookForm.Light }) ?? false))
        {
            return
            [
                .. file.Views.Contains(EffectWorld.Space) ? (BackdropKind[])[BackdropKind.Night, BackdropKind.Ruins] : [],
                .. file.Views.Contains(EffectWorld.Flat) ? (BackdropKind[])[BackdropKind.Dark, BackdropKind.Place] : [],
            ];
        }

        BackdropKind[] flat = file.Views.Contains(EffectWorld.Flat) ? [BackdropKind.Place, BackdropKind.Dark, BackdropKind.Bright] : [];
        BackdropKind[] deep = file.Views.Contains(EffectWorld.Space) ? [BackdropKind.Yard, BackdropKind.Ruins, BackdropKind.Floor, BackdropKind.LowSun] : [];
        deep = file.Theme == EffectTheme.MagicAndEnergy ? [.. deep.OrderBy(kind => kind != BackdropKind.Ruins)] : deep;
        return file.Style == ArtStyleName.PixelArt ? [.. flat, .. deep] : [.. deep, .. flat];
    }

    private static BackdropKind FindBestBackdrop(EffectFile file)
    {
        const float LongestCloseUp = 8f;

        return file switch
        {
            { Blur.SharpUntil: < LongestCloseUp } => BackdropKind.CloseUp,
            { Blur: not null } => BackdropKind.ToyWorld,
            { BrightLight.SunBrightness: > 0f } => BackdropKind.LowSun,
            { BrightLight: not null } => BackdropKind.Workshop,
            { Screen: ScreenValues shown } when file.Views.Contains(EffectWorld.Space) => FindBestBackdrop(shown.Form),
            { Mood: not null } or { Screen: not null } or { Change: not null } or { Style: ArtStyleName.PixelArt } => BackdropKind.Place,
            { Theme: EffectTheme.FireAndBlasts } when file.Views.Contains(EffectWorld.Space) && (file.Spot is not null || HasLampPart(file)) =>
                HasLampPart(file) ? BackdropKind.Night : file.Spot == EffectSpot.Chimney ? BackdropKind.LowSun : BackdropKind.ToyWorld,
            { Theme: EffectTheme.MagicAndEnergy } when file.Views.Contains(EffectWorld.Space) => BackdropKind.Ruins,
            _ when Bends(file) => BackdropKind.Place,
            _ when LiesOnGround(file) && file.Views.Contains(EffectWorld.Space) => BackdropKind.Yard,
            _ when CountCones(file) > 1 => BackdropKind.Stage,
            _ when HasLampOnlyInSpace(file) => BackdropKind.Street,
            _ => BackdropKind.Dark,
        };
    }

    private static BackdropKind FindBestBackdrop(ScreenForm form)
    {
        return form switch
        {
            ScreenForm.Tv => BackdropKind.Place,
            ScreenForm.Film or ScreenForm.Fisheye or ScreenForm.Signal => BackdropKind.Yard,
            ScreenForm.Danger => BackdropKind.Ruins,
            ScreenForm.NightVision => BackdropKind.Night,
            ScreenForm.BigPixels or ScreenForm.Frost => BackdropKind.ToyWorld,
            _ => BackdropKind.Street,
        };
    }

    private static int CountCones(EffectFile file)
    {
        return file.Parts?.Count(part => part is LampPart { ConeDegrees: not null } && !EffectTimes.IsOff(part)) ?? 0;
    }

    private static bool HasLampOnlyInSpace(EffectFile file)
    {
        return !file.Views.Contains(EffectWorld.Flat) && HasLampPart(file);
    }

    private static bool HasLampPart(EffectFile file)
    {
        return file.Parts?.Any(part => part is LampPart && !EffectTimes.IsOff(part)) ?? false;
    }

    /// <summary>Whether it needs ground, because it leaves marks there or warns of a hit.</summary>
    private static bool LiesOnGround(EffectFile file)
    {
        return file.Parts?.Any(part => part is MarkPart or ShapePart { Form: ShapeForm.Circle or ShapeForm.Slice or ShapeForm.Strip }) ?? false;
    }

    private static bool Bends(EffectFile file)
    {
        return file.Parts?.Any(part => part is BendPart) ?? false;
    }
}
