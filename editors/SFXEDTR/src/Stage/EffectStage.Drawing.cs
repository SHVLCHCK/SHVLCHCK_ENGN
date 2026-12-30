// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;

namespace Shvlchck.Editors.SFXEDTR;

/// <content>How the backdrop and the effect are drawn.</content>
internal sealed partial class EffectStage
{
    /// <summary>Draws the effect in front of its backdrop into a picture.</summary>
    /// <param name="picture">The picture.</param>
    /// <param name="blend">How far the moment is between the last two steps.</param>
    public void DrawInto(DrawnPicture picture, float blend = 1f)
    {
        TakeMirrorOfRoad(Backdrop);

        if (IsChange)
        {
            TakeMirrorOfRoad(ChangesFrom);
            changeShow.Prepare(new ScreenSize(picture.Texture.Width, picture.Texture.Height), Chance, drawBefore);
        }

        picture.Draw(draw, blend);
    }

    /// <summary>Takes what a wet road mirrors. It has to be done before the picture of the effect is begun.</summary>
    private void TakeMirrorOfRoad(BackdropKind? place)
    {
        if (FindSpace(place) is SpaceEntry space && backdrops.FindRoad(space) is StreetRoad road && !road.IsMirrorTaken(HasWeather))
        {
            road.TakeMirror(CreateDrawing(space), HasWeather);
        }
    }

    /// <summary>Gives what draws a place without an effect.</summary>
    private Action<Frame> CreateDrawing(SpaceEntry space)
    {
        return frame =>
        {
            frame.UseCamera(new Camera { View = CameraView.Perspective });
            frame.UseBrightLight(usualBrightLight);
            spaceView.UseLight(frame, space, getsDark: false, HasWeather);
            backdrops.DrawSpace(frame, space, hasLamps: true, HasWeather);
        };
    }

    /// <summary>Draws the effect in front of its backdrop. For a change, call <see cref="DrawInto"/>.</summary>
    public void Draw(Frame frame)
    {
        if (file is null)
        {
            return;
        }

        DrawPicture(frame, !IsChange ? Backdrop : changeShow.IsBefore ? Before : After);

        if (IsChange)
        {
            changeShow.Use(frame);
        }

        if (screen is not null)
        {
            screen.Use(frame);

            if (ShowsTexts)
            {
                SampleTexts.DrawGame(frame, backdrops.Training.Words);
            }
        }
    }

    /// <summary>Draws a backdrop and everything in front of it, or a menu for null.</summary>
    private void DrawPicture(Frame frame, BackdropKind? kind)
    {
        if (kind is not BackdropKind shown)
        {
            SampleTexts.DrawMenu(frame, backdrops.Training.Words);
            return;
        }

        BackdropKind chosen = Backdrop;
        Backdrop = shown;
        UseMood();

        if (Space is SpaceEntry space)
        {
            DrawSpace(frame, space);
        }
        else
        {
            DrawFlat(frame);
        }

        Backdrop = chosen;
    }

    private void DrawFlat(Frame frame)
    {
        if (tones is not null)
        {
            tones.Draw(frame, backdrops, hasWords: ShowsTexts);
            return;
        }

        if (rooms is not null)
        {
            frame.UseCamera(AimFlatCamera(frame.ScreenSize));
            rooms.Draw(frame, backdrops, hasWords: ShowsTexts);
            return;
        }

        frame.Clear(Color.Black);
        frame.UseCamera(AimFlatCamera(frame.ScreenSize));
        feel.Show(frame, frame.Blend, world);
        frame.UseEffects(world);
        brightLight?.Use(frame);

        if (Backdrop == BackdropKind.Place)
        {
            backdrops.DrawPlace(frame, hasFigure: Figures is null);
            backdrops.DrawFlatProps(frame, Spot, new Vector2(backdrops.File.Place.Effect.X, backdrops.File.Place.Effect.Y));
            DrawLampOfPlace(frame);
        }
        else if (pond is not null)
        {
            float height = flatCamera.ViewHeight;
            pondView = new Vector2(height * frame.ScreenSize.Width / frame.ScreenSize.Height, height);
            pond.Draw(frame, new Vector2(flatCamera.Target.X, flatCamera.Target.Y), pondView.Value);
        }
        else if (Backdrop == BackdropKind.Shop)
        {
            backdrops.DrawShop(frame, FlatGround, isLit: HasLamp);
        }
        else
        {
            backdrops.DrawWall(frame, Backdrop == BackdropKind.Dark ? backdrops.File.Dark : backdrops.File.Bright, isLit: HasLamp);
            backdrops.DrawFlatProps(frame, Spot, new Vector2(0f, FlatGround));

            if (show?.Scene.Crowd is SceneCrowdEntry crowd)
            {
                Vector2 ground = new(0f, FlatGround);
                float viewWidth = flatCamera.ViewHeight * frame.ScreenSize.AspectRatio;
                backdrops.Crowd.Draw(frame, crowd, ground.Y, show.Lanterns.Select(lantern => ground + lantern), viewWidth);
            }
        }

        Figures?.Draw(frame, backdrops, TrainingLayer);

        Player.Draw(frame, frame.Blend);
    }

    /// <summary>Pixel art looks right only when each of its pixels covers the same whole number of pixels of the screen.</summary>
    internal float FindViewHeight(ScreenSize size)
    {
        if (rooms is not null)
        {
            return rooms.FindViewHeight(size);
        }

        float wanted = pond?.ViewHeight ?? FittingViewHeight;

        if (Backdrop != BackdropKind.Place && pond is null)
        {
            return wanted;
        }

        float pixelsPerUnit = pond is not null ? backdrops.File.Pond.PixelsPerUnit : backdrops.File.Place.PixelsPerUnit;
        float scale = MathF.Round(size.Height / (wanted * pixelsPerUnit));
        return scale < 1f ? wanted : size.Height / (scale * pixelsPerUnit);
    }

    private void DrawLampOfPlace(Frame frame)
    {
        if (mood is null)
        {
            return;
        }

        LampEntry lamp = backdrops.File.Place.Lamp;
        frame.Draw(new Lamp(lamp.Reach)
        {
            Position = new Vector3(lamp.X, lamp.Y, 0f),
            Color = lamp.Color,
            Strength = lamp.Strength * (1f - GetBrightness(world.LightColor)),
        });
    }

    /// <summary>By day, nobody needs a lamp.</summary>
    private static float GetBrightness(Color color)
    {
        return MathF.Max(color.Red, MathF.Max(color.Green, color.Blue));
    }

    private void DrawSpace(Frame frame, SpaceEntry space)
    {
        frame.Clear(space.Background);
        frame.UseCamera(AimSpaceCamera(frame.Blend));
        feel.Show(frame, frame.Blend, world);
        frame.UseEffects(world);

        if (sky is null && space is { Meadow: not null, Sky: SkyEntry usualSky } && meadow is not null)
        {
            meadow.UseSky(frame, spaceView.FindLight(space, getsDark: false), usualSky, HasWeather);
            weather?.Use(frame, meadow.Sky.Sky, meadow.Sky.Haze, meadow.Sky.Light);
        }
        else if (sky is null)
        {
            spaceView.UseLight(frame, space, getsDark: brightLight?.BrightLight.Eyes is not null, HasWeather, show?.Scene.IsEvening ?? false);
            weather?.Use(frame, spaceView.Sky, spaceView.Haze, spaceView.Light);
        }
        else
        {
            sky.Light.ShadowDistance = space.Sun.ShadowDistance;
            sky.Use(frame);
        }

        if (brightLight is not null)
        {
            brightLight.Use(frame);
        }
        else if ((space.HasBrightLight ?? false) || file?.Sky is { IsPainted: true })
        {
            frame.UseBrightLight(usualBrightLight);
        }

        blur?.Use(frame);

        // While a change shows two places, the marks belong only to the one that was chosen.
        bool showsMarks = marks is not null && (space.Meadow is not null || space.Walk is not null);

        if (showsMarks)
        {
            frame.UseGroundMemory(marks!.Memory);
        }

        backdrops.DrawSpace(frame, space, hasLamps: !((space.LampsMakeRoom ?? false) && CountCones(file!) > 0), HasWeather);
        backdrops.DrawSolidProps(frame, Spot);

        foreach (SolidEntry thing in show?.Scene.Things ?? [])
        {
            backdrops.DrawSolid(frame, thing);
        }

        // While a change shows two places, the water belongs only to the one that was chosen.
        if (space.Water is not null)
        {
            water?.DrawGround(frame);
            water?.Draw(frame);
        }

        if (space.Material is not null)
        {
            wearing?.Draw(frame, HasMarks ? GroundMarks.InGround : GroundMarks.None);
        }

        if (space.Meadow is not null)
        {
            meadow?.Draw(frame, Spot == EffectSpot.Meadow && Player.EffectCount > 0 ? FindOnPath(seconds) : null, HasWeather);
        }

        if (showsMarks)
        {
            marks!.Draw(frame, backdrops, spaceView.Eye);
        }

        Figures?.Draw(frame, backdrops, layer: 0);

        Player.Draw(frame, frame.Blend);
    }
}
