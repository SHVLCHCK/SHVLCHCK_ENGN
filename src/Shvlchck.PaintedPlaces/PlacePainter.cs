// 270101_code
// 270101_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.PaintedPlaces;

/// <summary>
/// Draws a painted place: its layers, which move against each other a little, its things with their lamps, and what flies through its air.
/// Dispose it to free its pictures.
/// </summary>
/// <remarks>It sets the camera, the shaking and the effects of light of the frame, so a game does not set others for the same frame.</remarks>
public sealed class PlacePainter : IDisposable
{
    /// <summary>
    /// The <see cref="Sprite.Layer"/> for people and everything else that a game draws in a place. This and the nine after it are between
    /// what is behind them and what is in front.
    /// </summary>
    public const int PeopleLayer = PlaceLayers.People;

    private const float UsualHaloReach = 24f;

    private readonly PaintedPlaceSet places;
    private readonly WorldEffects effects;
    private readonly SpriteSheet white;
    private readonly Dictionary<string, SpriteSheet> thingFiles = new(StringComparer.Ordinal);
    private readonly Dictionary<PaintedPicture, ScrollingBackground[]> pictures = [];

    /// <summary>Copies all pictures to the graphics card. Do this once, such as in <c>Load</c>.</summary>
    /// <param name="places">The places.</param>
    /// <param name="graphics">The graphics card.</param>
    /// <param name="filter">How the pictures look when they are drawn larger. Pixel art needs the usual value.</param>
    public PlacePainter(PaintedPlaceSet places, GraphicsDevice graphics, TextureFilter filter = TextureFilter.Pixelated)
    {
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(graphics);
        this.places = places;
        PlaceMotion view = places.File.View;
        effects = new WorldEffects { HaloStrength = view.HaloStrength ?? 0f, HaloReach = view.HaloReach ?? UsualHaloReach };

        Image pixel = new(1, 1);
        pixel.SetPixel(0, 0, Color.White);
        white = new SpriteSheet(graphics.CreateTexture(pixel), pixelsPerUnit: 1f);

        foreach (string file in places.Things.Values.Select(thing => thing.Thing.File).Distinct(StringComparer.Ordinal))
        {
            thingFiles.Add(file, new SpriteSheet(graphics.CreateTexture(Image.Load(places.Data, file), filter), pixelsPerUnit: 1f));
        }

        foreach (PaintedPicture picture in places.File.Pictures.Values.Distinct(ReferenceEqualityComparer.Instance).Cast<PaintedPicture>())
        {
            pictures.Add(picture, [.. picture.Layers.Select(layer => new ScrollingBackground(
                [new BackgroundLayer(Image.Load(places.Data, layer.Picture), layer.Speed)], pixelsPerUnit: 1f, graphics, filter))]);
        }
    }

    /// <summary>Draws the place. Then draw the people with the layer <see cref="PeopleLayer"/>, where <see cref="PlaceShow.FindFeet"/> says.</summary>
    /// <param name="frame">The frame, which has begun.</param>
    /// <param name="show">What the place looks like now. Before its first place, nothing is drawn.</param>
    /// <param name="blend">How far the picture is between the last two steps, such as <see cref="Frame.Blend"/>.</param>
    /// <exception cref="ArgumentException">Thrown when the show has the places of another file.</exception>
    public void Draw(Frame frame, PlaceShow show, float blend)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(show);

        if (show.Places != places)
        {
            throw new ArgumentException("The show has other places than the painter. Make both from the same PaintedPlaceSet.", nameof(show));
        }

        if (show.Picture is not PaintedPicture picture)
        {
            return;
        }

        Camera camera = show.Aim(frame.ScreenSize, blend);
        frame.UseCamera(camera);
        frame.ShakeView(show.GetShake(blend));
        UseLight(frame, show.GetLight(blend));
        DrawPicture(frame, picture, camera);

        for (int index = 0; index < show.ShownThings.Count; index++)
        {
            DrawThing(frame, show, show.ShownThings[index], picture, index, blend);
        }

        Vector2 view = show.GetView(blend);

        foreach (ShownAir air in show.Air)
        {
            if (air.Cloud.Count > 0)
            {
                DrawParticles(frame, air.Cloud, FindAirPlace(air, picture, view), air.Stream.Length ?? 1f, PlaceLayers.FindAir(picture, air.Stream.Layer), blend);
            }
        }

        DrawParticles(frame, show.Pieces, new Vector2(0f, view.Y), length: 1f, PlaceLayers.Pieces, blend);
    }

    /// <summary>Frees the pictures on the graphics card.</summary>
    public void Dispose()
    {
        white.Texture.Dispose();

        foreach (SpriteSheet file in thingFiles.Values)
        {
            file.Texture.Dispose();
        }

        foreach (ScrollingBackground layer in pictures.Values.SelectMany(layers => layers))
        {
            layer.Dispose();
        }
    }

    /// <summary>
    /// Finds the nearest layer behind the people whose upper left corner can be seen. In a high window its color goes on above the picture:
    /// in a room that is the ceiling, and not the sky in its window.
    /// </summary>
    private static Color FindColorAbove(PaintedPicture picture, ScrollingBackground[] drawn)
    {
        for (int index = drawn.Length - 1; index > 0; index--)
        {
            if (picture.Layers[index].IsInFront != true && drawn[index].Air.Alpha >= 1f)
            {
                return drawn[index].Air;
            }
        }

        return drawn[0].Air;
    }

    /// <summary>Air behind a layer moves with it to the sides. Up and down, it always fills the view.</summary>
    private static Vector2 FindAirPlace(ShownAir air, PaintedPicture picture, Vector2 view)
    {
        float x = air.Stream.Layer is int layer ? PlaceLayers.FindOrigin(picture.Layers[layer], view).X : 0f;
        return new Vector2(x, view.Y);
    }

    private void UseLight(Frame frame, in ShownLight light)
    {
        effects.LightColor = light.Light;
        effects.Mood = light.Mood;
        effects.DarkCorners = light.DarkCorners;
        frame.UseEffects(effects);
    }

    private void DrawPicture(Frame frame, PaintedPicture picture, Camera camera)
    {
        ScrollingBackground[] drawn = pictures[picture];
        frame.Clear(FindColorAbove(picture, drawn));

        for (int index = 0; index < drawn.Length; index++)
        {
            drawn[index].Draw(frame, camera, PlaceLayers.FindPicture(picture, index));
        }
    }

    private void DrawThing(Frame frame, PlaceShow show, ShownThing thing, PaintedPicture picture, int number, float blend)
    {
        float presence = thing.GetPresence(blend);
        Vector3 middle = new(show.FindMiddle(thing, picture, blend), 0f);
        frame.Draw(new Sprite(thingFiles[thing.Ready.Thing.File])
        {
            Region = thing.Ready.GetFrame(show.Seconds),
            Position = middle,
            Tint = Color.White with { Alpha = presence },
            Glow = new Glow(thing.Use.Shine ?? 0f, thing.Use.Halo ?? 0f),
            Layer = PlaceLayers.FindThing(picture, thing.Ready.Thing.Layer),
        });

        if (thing.Use.Lamp is ThingLamp lamp)
        {
            frame.Draw(new Lamp(lamp.Reach)
            {
                Position = middle,
                Color = lamp.Color,
                Strength = lamp.Strength * presence * show.GetFlicker(lamp.Flicker ?? 0f, number),
            });
        }
    }

    private void DrawParticles(Frame frame, ParticleCloud cloud, Vector2 offset, float length, int layer, float blend)
    {
        for (int index = 0; index < cloud.Count; index++)
        {
            Sprite sprite = cloud.CreateSprite(index, white, blend);
            frame.Draw(sprite with
            {
                Position = sprite.Position + new Vector3(offset, 0f),
                Size = sprite.Size!.Value * new Vector2(1f, length),
                Layer = layer,
            });
        }
    }
}
