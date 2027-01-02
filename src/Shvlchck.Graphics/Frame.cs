// 270102_code
// 270102_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Graphics.Fonts;
using Shvlchck.Graphics.Rendering;

namespace Shvlchck.Graphics;

/// <summary>One picture that a game draws. The engine shows it when the game's draw method returns.</summary>
/// <remarks>
/// The engine reuses this object, so do not keep it after the draw method returns.<br/>
/// A nearer thing covers a farther one, whatever the order in which they are drawn. Sprites with the same Z cover the
/// ones that were drawn before them. See-through things show what is behind them.<br/>
/// What is drawn on the screen covers the whole world.
/// </remarks>
public sealed class Frame
{
    private static readonly Camera DefaultCamera = new();

    private readonly GraphicsDevice? device;
    private readonly Camera screenCamera = new() { View = CameraView.Flat };
    private int freedCountAtStart;

    /// <summary>What the camera shows without shaking.</summary>
    private CameraPose calmPose;
    private Vector2 shakeOffset;
    private float zoom = 1f;
    private Vector3 zoomTarget;
    private BackgroundBlurPose? backgroundBlurPose;
    private GroundFogPose? groundFogPose;
    private SunbeamsPose? sunbeamsPose;

    /// <param name="device">The only device whose textures and meshes can be drawn. Tests without one use null.</param>
    internal Frame(GraphicsDevice? device)
    {
        this.device = device;
    }

    /// <summary>Gets how far this picture is between the last two simulation steps, from 0 to 1.</summary>
    /// <remarks>
    /// Draw a moving thing at <c>previous + ((current - previous) * Blend)</c>, where the two values are from before and
    /// after the last step. Movement then looks smooth on every display.
    /// </remarks>
    public float Blend { get; private set; }

    /// <summary>Gets the size of this picture. It changes when the player resizes the window.</summary>
    public ScreenSize ScreenSize { get; private set; }

    /// <summary>Gets whether <see cref="UseEffects"/> was called for this picture, so that a <see cref="Lamp"/> can shine in a flat view.</summary>
    /// <remarks><see cref="CanShowLamps"/> also knows about pictures with a perspective camera.</remarks>
    public bool HasEffects => EffectsPose is not null;

    /// <summary>Gets whether this picture shows a world with depth, which is one with a perspective camera. Ask after <see cref="UseCamera"/>.</summary>
    public bool IsInSpace => CameraPose.Eye is not null;

    /// <summary>
    /// Gets whether a <see cref="Lamp"/> can shine now: after <see cref="UseLight"/> with a perspective camera, and after
    /// <see cref="UseEffects"/> with a flat one. Ask after <see cref="UseCamera"/>.
    /// </summary>
    public bool CanShowLamps => IsInSpace ? LightPose is not null : HasEffects;

    /// <summary>Gets whether <see cref="UseBrightLight"/> was called for this picture, so that something can be brighter than white.</summary>
    public bool HasBrightLight => BrightLightPose is not null;

    /// <summary>The color behind everything else.</summary>
    internal Color BackgroundColor { get; private set; }

    internal CameraPose CameraPose
    {
        get
        {
            CameraPose pose = shakeOffset == Vector2.Zero ? calmPose : calmPose.Move(shakeOffset);
            return zoom == 1f ? pose : pose.Zoom(zoom, zoomTarget);
        }
    }

    /// <summary>The light on the things of the world, or null when they have their own colors.</summary>
    internal LightPose? LightPose { get; private set; }

    /// <summary>The sky behind the world, or null for the background color.</summary>
    internal SkyPose? SkyPose { get; private set; }

    /// <summary>The haze in the world, or null when the distance changes no color.</summary>
    internal HazePose? HazePose { get; private set; }

    /// <summary>What happens to the colors of the world, or null when they stay as they are.</summary>
    internal EffectsPose? EffectsPose { get; private set; }

    /// <summary>What things with a material mirror, or null for only the sky.</summary>
    internal Surroundings? Surroundings { get; private set; }

    /// <summary>The light that can be brighter than white, or null for plain colors.</summary>
    internal BrightLightPose? BrightLightPose { get; private set; }

    /// <summary>The blur of the background, or null when the picture shows none.</summary>
    internal BackgroundBlurPose? VisibleBlur => backgroundBlurPose is { Strength: > 0f } && CameraPose.Eye is not null ? backgroundBlurPose : null;

    /// <summary>The fog on the ground, or null when nobody can see one.</summary>
    internal GroundFogPose? VisibleGroundFog => groundFogPose is { Strength: > 0f } && CameraPose.Eye is not null ? groundFogPose : null;

    /// <summary>The beams of light, or null when nobody can see any.</summary>
    internal SunbeamsPose? VisibleSunbeams
        => sunbeamsPose is { Strength: > 0f } && CameraPose.Eye is not null && LightPose is { DirectLight: var light } && light != Vector3.Zero ? sunbeamsPose : null;

    /// <summary>Whether something in the air is laid over the finished world.</summary>
    internal bool HasVisibleAir => VisibleGroundFog is not null || VisibleSunbeams is not null;

    /// <summary>What changes the whole picture, or null when nothing does.</summary>
    internal PictureLooksPose? VisibleLooks { get; private set; }

    /// <summary>The change from another picture to this one, or null when there is none.</summary>
    internal ChangePose? VisibleChange { get; private set; }

    /// <summary>Whether the haze changes something. A flat view has no distances, so it has no haze.</summary>
    internal bool HasVisibleHaze => HazePose is not null && CameraPose.Eye is not null;

    internal DrawList DrawList { get; } = new();

    /// <summary>What is drawn on top of the world. Here Y points up from the top of the screen, as in the world.</summary>
    internal DrawList ScreenDrawList { get; } = new();

    /// <summary>Shows the screen's pixels as units of a flat world, with the top left corner of the screen at 0.</summary>
    internal CameraPose ScreenPose { get; private set; }

    /// <summary>Sets the color behind everything else. A frame that is never cleared is black.</summary>
    /// <remarks>It does not remove what was already drawn on this frame.</remarks>
    /// <param name="color">The color of the background.</param>
    public void Clear(Color color)
    {
        BackgroundColor = color;
    }

    /// <summary>Chooses what this picture shows. Without this call it is a new <see cref="Camera"/>.</summary>
    /// <remarks>
    /// One camera counts for the whole picture, also for what was drawn before this call. If a game calls this again, the
    /// last camera counts. Changing the camera afterwards has no effect on this picture.
    /// </remarks>
    /// <param name="camera">The camera to look through.</param>
    public void UseCamera(Camera camera)
    {
        ArgumentNullException.ThrowIfNull(camera);
        calmPose = new CameraPose(camera, ScreenSize);
    }

    /// <summary>Moves the finished view a little, for a view that shakes. Use it with a <see cref="ViewShake"/>.</summary>
    /// <remarks>
    /// It changes only what is seen. The camera stays as it is, so <see cref="Camera.ScreenToWorld"/> still finds the same place below the
    /// mouse, and nothing moves on the screen. Pixel art moves by whole pixels of the picture.<br/>
    /// One offset counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts.
    /// </remarks>
    /// <param name="offset">How far to the right and up the view moves, in units of the world at the target of the camera.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when a part of it is not an ordinary number.
    /// </exception>
    public void ShakeView(Vector2 offset)
    {
        NumberCheck.ThrowIfNotFinite(offset, nameof(offset));
        shakeOffset = offset;
    }

    /// <summary>Shows the world a little larger for a moment, such as when something heavy hits. Use it as <see cref="ShakeView"/>.</summary>
    /// <remarks>
    /// It changes only what is seen, as <see cref="ShakeView"/>. Pixel art stays as it is, because its pixels must have a whole size and would
    /// jump to twice as large.<br/>
    /// One zoom counts for the whole picture. If a game calls this again, the last one counts.
    /// </remarks>
    /// <param name="factor">How much larger. 1 changes nothing, and 1.05 is a lot for a hit.</param>
    /// <param name="toward">The place that stays where it is on the picture.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the factor is not above 0, or the place is not made of ordinary numbers.
    /// </exception>
    public void ZoomView(float factor, Vector3 toward)
    {
        NumberCheck.ThrowIfNotAboveZero(factor, nameof(factor));
        NumberCheck.ThrowIfNotFinite(toward, nameof(toward));
        zoom = factor;
        zoomTarget = toward;
    }

    /// <summary>Finds where a place of the world is on the picture, such as for a word above a figure.</summary>
    /// <remarks>Call <see cref="UseCamera"/> before. A view that shakes makes no difference, so that a word stays easy to read.</remarks>
    /// <param name="position">The place in the world.</param>
    /// <returns>The place in pixels for <see cref="DrawOnScreen(in Sprite)"/>, or null when it is behind the camera.</returns>
    public Vector2? FindOnScreen(Vector3 position)
    {
        NumberCheck.ThrowIfNotFinite(position, nameof(position));
        return calmPose.FindOnPicture(position, ScreenSize);
    }

    /// <summary>Finds how many pixels one unit of the world is wide on the picture, as far away as a place.</summary>
    /// <remarks>Call <see cref="UseCamera"/> before.</remarks>
    /// <param name="position">The place in the world.</param>
    /// <returns>The number of pixels.</returns>
    public float FindPixelsPerUnit(Vector3 position)
    {
        NumberCheck.ThrowIfNotFinite(position, nameof(position));
        return ScreenSize.Height / calmPose.GetViewHeightAt(position);
    }

    /// <summary>Chooses the light on this picture's meshes and lit sprites. Without this call everything has its own colors.</summary>
    /// <remarks>
    /// One light counts for the whole picture and all its layers, also for what was drawn before this call. If a game calls this
    /// again, the last light counts. Changing the light afterwards has no effect on this picture.<br/>
    /// It changes no texts and nothing on the screen, and only sprites with <see cref="Sprite.IsLit"/>. <see cref="MeshInstance.IsLit"/>
    /// takes a mesh out. With a perspective camera, a <see cref="Lamp"/> adds light around a place.
    /// </remarks>
    /// <param name="light">The light.</param>
    public void UseLight(Light light)
    {
        ArgumentNullException.ThrowIfNull(light);
        LightPose = new LightPose(light);
    }

    /// <summary>Draws a sky behind everything, in place of the color from <see cref="Clear"/>.</summary>
    /// <remarks>
    /// One sky counts for the whole picture. If a game calls this again, the last sky counts. Changing the sky afterwards has no
    /// effect on this picture.<br/>
    /// It is made for a perspective camera. A flat one looks the same way everywhere, so it shows one color of the sky.
    /// </remarks>
    /// <param name="sky">The sky.</param>
    public void UseSky(Sky sky)
    {
        ArgumentNullException.ThrowIfNull(sky);
        SkyPose = new SkyPose(sky, Blend);
    }

    /// <summary>Fills the air with a haze, so that things far away get its color.</summary>
    /// <remarks>
    /// One haze counts for the whole picture and all its layers, also for what was drawn before this call. If a game calls this
    /// again, the last haze counts. Changing the haze afterwards has no effect on this picture.<br/>
    /// It changes meshes, sprites and texts of the world, but not the sky and nothing on the screen.
    /// <see cref="MeshInstance.HasHaze"/> takes a mesh out. A flat camera shows no haze, because nothing is far from it.
    /// </remarks>
    /// <param name="haze">The haze.</param>
    public void UseHaze(Haze haze)
    {
        ArgumentNullException.ThrowIfNull(haze);
        HazePose = new HazePose(haze);
    }

    /// <summary>Changes the colors of the world: a light everywhere, <see cref="Lamp"/>s, glow, a mood, dark corners and a flash.</summary>
    /// <remarks>
    /// One set of effects counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last
    /// one counts. Changing the effects afterwards has no effect on this picture.<br/>
    /// Without this call, the picture is drawn without any extra work.
    /// </remarks>
    /// <param name="effects">The effects.</param>
    public void UseEffects(WorldEffects effects)
    {
        ArgumentNullException.ThrowIfNull(effects);
        EffectsPose = new EffectsPose(effects);
    }

    /// <summary>Lets light in this picture be brighter than white, with glare, a sun and eyes that adapt.</summary>
    /// <remarks>
    /// One bright light counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one
    /// counts. Changing it afterwards has no effect on this picture.<br/>
    /// It works with everything else, such as <see cref="UseEffects"/> and <see cref="UseLight"/>. A <see cref="Glow"/>, a
    /// <see cref="MeshInstance.OwnLight"/>, a <see cref="Lamp"/> and a <see cref="Light"/> can then be brighter than 1.
    /// </remarks>
    /// <param name="brightLight">How a screen shows such light.</param>
    public void UseBrightLight(BrightLight brightLight)
    {
        ArgumentNullException.ThrowIfNull(brightLight);
        BrightLightPose = new BrightLightPose(brightLight);
    }

    /// <summary>Lets things with a <see cref="Material"/> mirror what is around them. Without this call, they mirror only the sky.</summary>
    /// <remarks>
    /// One picture of the surroundings counts for the whole picture. If a game calls this again, the last one counts.<br/>
    /// The engine takes the picture on the first frame that has something with a material, from everything that the game draws on it.
    /// </remarks>
    /// <param name="surroundings">Where the picture is taken, and when.</param>
    public void UseSurroundings(Surroundings surroundings)
    {
        ArgumentNullException.ThrowIfNull(surroundings);
        Surroundings = surroundings;
    }

    /// <summary>Lets rain, hail, snow or ash fall around the camera, and makes the world as wet and as white as the weather says.</summary>
    /// <remarks>
    /// One weather counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts.
    /// Changing it afterwards has no effect on this picture.<br/>
    /// It needs a perspective camera. A flat one shows it with a <see cref="FlatWeather"/>. Meshes that take the light get wet and white, and so do things with a
    /// <see cref="Material"/>, <see cref="CopiedMesh"/>es, <see cref="Grass"/> and <see cref="Flag"/>s. Sprites, glass and things in a
    /// <see cref="Guise"/> stay as they are. In a dry world without snow, everything looks as it does without this call.
    /// </remarks>
    /// <param name="weather">The weather.</param>
    public void UseWeather(Weather weather)
    {
        ArgumentNullException.ThrowIfNull(weather);
        DrawList.Use(weather.GetPose(Blend));
    }

    /// <summary>Shows what a memory of the ground knows: marks in the ground and the snow, grass that was trodden down, and fog that opens.</summary>
    /// <remarks>
    /// One memory counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts. The
    /// picture shows what the memory knows when it is drawn, which is after the last step.<br/>
    /// It needs a perspective camera, and a flat one shows none of it. Only a mesh with <see cref="MeshInstance.Marks"/> shows dents.
    /// <see cref="Grass"/> and a <see cref="GroundFog"/> need nothing else.
    /// </remarks>
    /// <param name="memory">The memory.</param>
    public void UseGroundMemory(GroundMemory memory)
    {
        ArgumentNullException.ThrowIfNull(memory);
        DrawList.Memory = memory;
    }

    /// <summary>Blurs the world far away from the camera. It needs a perspective camera, because nothing is far from a flat one.</summary>
    /// <remarks>
    /// One blur counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts.
    /// Changing it afterwards has no effect on this picture.<br/>
    /// Meshes and the solid parts of sprites have a distance. Something see-through is as blurred as what is behind it.
    /// </remarks>
    /// <param name="blur">The blur.</param>
    public void UseBackgroundBlur(BackgroundBlur blur)
    {
        ArgumentNullException.ThrowIfNull(blur);
        backgroundBlurPose = new BackgroundBlurPose(blur);
    }

    /// <summary>Lays fog on the ground of the world. It needs a perspective camera, because nothing is far from a flat one.</summary>
    /// <remarks>
    /// One fog counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one counts.
    /// Changing it afterwards has no effect on this picture.<br/>
    /// Water mirrors the world without the fog. Something see-through gets as much fog as what is behind it.
    /// </remarks>
    /// <param name="fog">The fog.</param>
    public void UseGroundFog(GroundFog fog)
    {
        ArgumentNullException.ThrowIfNull(fog);
        groundFogPose = new GroundFogPose(fog);
    }

    /// <summary>Shows the light in the air where something throws a shadow. It needs a perspective camera and <see cref="UseLight"/>.</summary>
    /// <remarks>
    /// One set of beams counts for the whole picture, also for what was drawn before this call. If a game calls this again, the last one
    /// counts. Changing them afterwards has no effect on this picture.<br/>
    /// Water mirrors the world without them.
    /// </remarks>
    /// <param name="beams">The beams.</param>
    public void UseSunbeams(Sunbeams beams)
    {
        ArgumentNullException.ThrowIfNull(beams);
        sunbeamsPose = new SunbeamsPose(beams);
    }

    /// <summary>Changes how the whole finished picture looks, such as on an old TV.</summary>
    /// <remarks>
    /// If a game calls this again, the last looks count. Changing them afterwards has no effect on this picture. Looks that have no strength
    /// cost nothing.
    /// </remarks>
    /// <param name="looks">The looks.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of their numbers is not possible.
    /// </exception>
    public void UseLooks(PictureLooks looks)
    {
        ArgumentNullException.ThrowIfNull(looks);
        PictureLooksUniforms uniforms = PictureLooksUniforms.From(looks, ScreenSize);
        VisibleLooks = uniforms.ChangesSomething ? new PictureLooksPose(uniforms, looks.CoverScreen) : null;
    }

    /// <summary>Shows a moment on the way from an old picture to this one. <see cref="PictureChanger"/> does this for a game.</summary>
    /// <remarks>If a game calls this again, the last change counts.</remarks>
    /// <param name="before">The old picture. It covers the whole new one.</param>
    /// <param name="look">What the change looks like.</param>
    /// <param name="share">How far it has come, from 0 for only the old picture to 1 for only this one.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the texture was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the texture belongs to another run of the game.
    /// </exception>
    public void UseChange(Texture before, in ChangeLook look, float share)
    {
        ArgumentNullException.ThrowIfNull(before);
        look.ThrowIfImpossible();
        NumberCheck.ThrowIfNotPart(share, nameof(share));
        DrawableCheck.ThrowIfUnusable(before, device);
        VisibleChange = share < 1f ? new ChangePose(before, look, share) : null;
    }

    /// <summary>Bends the picture at one place, such as above a fire.</summary>
    /// <param name="bend">What bends it.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of its numbers is not possible.
    /// </exception>
    public void Draw(in Bend bend)
    {
        bend.ThrowIfImpossible();
        DrawList.Add(bend);
    }

    /// <summary>Draws water that is seen from the side, with its splashes. It mirrors what is above it, and bends and colors what is in it.</summary>
    /// <param name="water">The water.</param>
    /// <exception cref="ArgumentException">Thrown when it has no line or no look, or when one of its numbers is not possible.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the camera is not flat.</exception>
    public void Draw(in SideWater water)
    {
        water.ThrowIfImpossible();
        ThrowIfNotFlat("water from the side", "Water or Sea");
        DrawList.GetFlat(bendsPicture: true).Add(water, Blend, FindFlatView());
    }

    /// <summary>Draws fog in a flat view.</summary>
    /// <param name="fog">The fog.</param>
    /// <exception cref="ArgumentException">Thrown when one of its numbers is not possible.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the camera is not flat.</exception>
    public void Draw(in FogBank fog)
    {
        fog.ThrowIfImpossible();
        ThrowIfNotFlat("a bank of fog", "UseGroundFog");
        DrawList.GetFlat().Add(fog);
    }

    /// <summary>Draws slime in a flat view.</summary>
    /// <param name="slime">What it looks like.</param>
    /// <param name="drops">Where it is. Without any drops, nothing is drawn.</param>
    /// <exception cref="ArgumentException">Thrown when there are too many drops, or when one of the numbers is not possible.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the camera is not flat.</exception>
    public void Draw(in Slime slime, ReadOnlySpan<SlimeDrop> drops)
    {
        slime.ThrowIfImpossible(drops);
        ThrowIfNotFlat("slime", "a mesh with a Material");

        if (!drops.IsEmpty)
        {
            DrawList.GetFlat().Add(slime, drops);
        }
    }

    /// <summary>Draws a sprite that wobbles, in place of the sprite itself.</summary>
    /// <param name="jelly">The sprite and how it wobbles.</param>
    /// <exception cref="ArgumentException">Thrown when it has no wobble or is turned, or for the same reasons as when the sprite is drawn.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the camera is not flat.</exception>
    public void Draw(in Jelly jelly)
    {
        jelly.ThrowIfImpossible();
        ThrowIfNotFlat("a jelly", "the sprite with another Size");
        Sprite sprite = jelly.Sprite;
        SpriteInstance instance = SpriteInstance.Create(sprite);
        sprite.Glow.ThrowIfImpossible();
        Texture texture = sprite.Sheet.Texture;
        DrawableCheck.ThrowIfUnusable(texture, device);
        PixelRegion region = sprite.Region ?? new PixelRegion(0, 0, texture.Width, texture.Height);
        Vector2 pixel = texture.Filter == TextureFilter.Pixelated ? Vector2.Abs(instance.Size) / new Vector2(region.Width, region.Height) : Vector2.Zero;

        if (instance.Size.X != 0f && instance.Size.Y != 0f)
        {
            DrawList.GetFlat().Add(new JellyInstance(instance, texture, jelly.Wobble.FindShown(Blend), sprite.Glow, pixel), sprite.Layer);
        }
    }

    /// <summary>Draws the surface of still water or a river, which mirrors the world and shows the ground below it.</summary>
    /// <remarks>
    /// It needs a perspective camera, because a flat one sees no difference between looking along the water and looking down.
    /// </remarks>
    /// <param name="water">The water.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the mesh or look is missing, the mesh is not flat and level, or one of the numbers is not possible.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the mesh was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the mesh belongs to another run of the game.
    /// </exception>
    public void Draw(in Water water)
    {
        WaterInstance instance = WaterInstance.Create(water, Blend);
        DrawableCheck.ThrowIfUnusable(water.Mesh, device);
        DrawList.Add(instance);
    }

    /// <summary>Draws a sea with waves that reaches the horizon.</summary>
    /// <remarks>It needs a perspective camera. The camera can go below the water too.</remarks>
    /// <param name="sea">The sea.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the waves or the look are missing, or one of the numbers is not possible.
    /// </exception>
    public void Draw(in Sea sea)
    {
        DrawList.Add(WaterInstance.Create(sea, Blend));
    }

    /// <summary>Draws something that the graphics card paints by itself, such as a cloud of smoke or a glow.</summary>
    /// <remarks>Call <see cref="UseCamera"/> before, because the camera decides which way it faces.</remarks>
    /// <param name="painting">What to paint.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of its numbers is not possible.
    /// </exception>
    public void Draw(in Painting painting)
    {
        painting.ThrowIfImpossible();

        if (PaintingInstance.IsOnSurface(painting, calmPose))
        {
            // The view can be a little larger than without zooming, and never much smaller, so the calm one is good enough for the corners.
            DrawList.Add(PaintingInstance.OnSurface(painting, calmPose), painting.Layer, painting.IsLit, isOnSurface: true, painting.IsBelowOthers);
            return;
        }

        DrawList.Add(PaintingInstance.From(painting, calmPose), painting.Layer, painting.IsLit, isBelowOthers: painting.IsBelowOthers);
    }

    /// <summary>Draws a mixed pattern on something flat or on a ball, such as a magic circle or a shield.</summary>
    /// <remarks>Call <see cref="UseCamera"/> before, because the camera decides which way it faces.</remarks>
    /// <param name="painting">What to paint.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of its numbers is not possible.
    /// </exception>
    public void Draw(in PatternPainting painting)
    {
        painting.ThrowIfImpossible();
        DrawList.Add(PatternInstance.From(painting, calmPose), painting.Layer, IsInSpace);
    }

    /// <summary>Draws a painted picture that moves a little by itself, such as on a card.</summary>
    /// <param name="picture">The picture.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when it has no texture, or when one of its numbers is not possible.
    /// </exception>
    public void Draw(in LivingPicture picture)
    {
        picture.ThrowIfImpossible();
        DrawableCheck.ThrowIfUnusable(picture.Texture, device);
        DrawList.Add(picture);
    }

    /// <summary>Draws a painting with depth, whose clouds drift and whose lights breathe, such as behind a title.</summary>
    /// <param name="picture">The painting.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when it has no textures, or when one of its numbers is not possible.
    /// </exception>
    public void Draw(in DeepPicture picture)
    {
        picture.ThrowIfImpossible();
        DrawableCheck.ThrowIfUnusable(picture.Texture, device);
        DrawableCheck.ThrowIfUnusable(picture.Guide, device);
        DrawList.Add(picture);
    }

    /// <summary>Draws something with a raised edge, such as the metal frame of a card, a gem or a crest.</summary>
    /// <param name="relief">The thing.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when it has no look, when a sign is missing, or when one of its numbers is not possible.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no sign with this name.
    /// </exception>
    public void Draw(in Relief relief)
    {
        Texture? texture = FindTexture(relief);
        DrawList.Add(ReliefInstance.From(relief), texture, relief.Layer);
    }

    /// <summary>
    /// Keeps everything together that is drawn from now on, until <see cref="EndTogether"/>: each thing covers the ones that were drawn before it,
    /// also when it is turned away from the camera. Everything else is in front of all of it or behind all of it.
    /// </summary>
    /// <remarks>
    /// It is for flat things that lie on each other, such as the frame, the picture and the texts of a card that is tilted. It counts for sprites,
    /// texts, signs, <see cref="Relief"/>, <see cref="LivingPicture"/>, <see cref="Painting"/> and <see cref="PatternPainting"/> in the world.
    /// </remarks>
    /// <param name="place">Where the whole thing is. How far this is from the camera decides what is in front of it.</param>
    /// <exception cref="InvalidOperationException">Thrown when the last ones were not ended.</exception>
    public void BeginTogether(Vector3 place)
    {
        NumberCheck.ThrowIfNotFinite(place, nameof(place));

        if (DrawList.IsTogether)
        {
            throw new InvalidOperationException("BeginTogether was called twice. Call EndTogether before the next thing begins.");
        }

        DrawList.BeginTogether(place);
    }

    /// <summary>Ends what <see cref="BeginTogether"/> began.</summary>
    /// <exception cref="InvalidOperationException">Thrown when nothing was begun.</exception>
    public void EndTogether()
    {
        if (!DrawList.IsTogether)
        {
            throw new InvalidOperationException("EndTogether was called without BeginTogether. Call BeginTogether before the first thing that belongs together.");
        }

        DrawList.EndTogether();
    }

    /// <summary>Draws a mixed pattern on a band, such as a beam. It has a bright middle in the hot color, and the pattern runs along it.</summary>
    /// <remarks>
    /// Call <see cref="UseCamera"/> before, because the band shows its broad side to the camera. The band has the colors of its points, and
    /// <see cref="MixedPattern.RingWidth"/> is how wide its bright middle is. A way needs at least two places. The frame does not keep the list.
    /// </remarks>
    /// <param name="painting">How it looks. Its size, its position and where it was hit make no difference.</param>
    /// <param name="points">The way, from one end to the other.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible.
    /// </exception>
    public void Draw(in PatternPainting painting, ReadOnlySpan<RibbonPoint> points)
    {
        painting.ThrowIfImpossible();

        foreach (ref readonly RibbonPoint point in points)
        {
            point.ThrowIfImpossible();
        }

        PatternBandBuilder.Add(painting, points, calmPose, DrawList);
    }

    /// <summary>Draws a band between two ways, such as the light behind a sword, from its handle to its tip.</summary>
    /// <remarks>
    /// It is brightest at the outer way and fades toward the inner one. A way needs at least two places. Pixel art in a flat world stays on whole
    /// pixels. The frame does not keep the list.
    /// </remarks>
    /// <param name="ribbon">How it looks.</param>
    /// <param name="edges">Both ways, from one end to the other.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible.
    /// </exception>
    public void Draw(in Ribbon ribbon, ReadOnlySpan<RibbonEdge> edges)
    {
        ribbon.ThrowIfImpossible();

        foreach (ref readonly RibbonEdge edge in edges)
        {
            edge.ThrowIfImpossible();
        }

        RibbonBuilder.Add(ribbon, edges, calmPose, DrawList);
    }

    /// <summary>Draws the shape of a sprite in one color, or an edge around it. The sprite itself is not drawn.</summary>
    /// <param name="silhouette">The color, and what of the shape to draw.</param>
    /// <param name="sprite">The sprite. Less alpha in its tint makes the shape fainter too.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible, or for the same reasons as when the sprite is drawn.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the texture was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the texture belongs to another run of the game.
    /// </exception>
    public void Draw(in Silhouette silhouette, in Sprite sprite)
    {
        silhouette.ThrowIfImpossible();
        SpriteInstance instance = SpriteInstance.Create(sprite);
        DrawableCheck.ThrowIfUnusable(sprite.Sheet.Texture, device);
        Silhouette look = Fit(silhouette, sprite.Position, sprite.Tint.Alpha);

        if (sprite.Sheet.Texture.Filter == TextureFilter.Pixelated && sprite.Sheet.PixelsPerUnit > 0f)
        {
            float pixel = MathF.Abs(instance.Size.X) / MathF.Max((sprite.Region?.Width ?? sprite.Sheet.Texture.Width), 1);
            look = look with { Width = pixel > 0f ? MathF.Max(MathF.Round(silhouette.Width / pixel), 1f) * pixel : look.Width };
        }

        DrawList.Add(new SilhouetteInstance(look, sprite.Sheet.Texture, sprite.Layer) { Sprite = instance }, sprite.PartOf);
    }

    /// <summary>Draws the shape of a mesh in one color, or an edge around it. The mesh itself is not drawn.</summary>
    /// <param name="silhouette">The color, and what of the shape to draw.</param>
    /// <param name="mesh">The mesh. Less alpha in its tint makes the shape fainter too.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible, or for the same reasons as when the mesh is drawn.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the mesh or texture was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the mesh or texture belongs to another run of the game.
    /// </exception>
    public void Draw(in Silhouette silhouette, in MeshInstance mesh)
    {
        silhouette.ThrowIfImpossible();
        DrawableCheck.ThrowIfWrong(mesh);
        DrawableCheck.ThrowIfUnusable(mesh.Mesh, device);
        DrawableCheck.ThrowIfUnusable(mesh.Texture, device);
        DrawList.Add(new SilhouetteInstance(Fit(silhouette, mesh.Position, mesh.Tint.Alpha), mesh.Texture, mesh.Layer) { IsMesh = true, Mesh = mesh });
    }

    /// <summary>Draws a sprite in a guise, such as one that is burning away, in place of the sprite itself.</summary>
    /// <param name="guise">What happens to the sprite.</param>
    /// <param name="sprite">The sprite.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible, or for the same reasons as when the sprite is drawn.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the texture was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the texture belongs to another run of the game.
    /// </exception>
    public void Draw(in Guise guise, in Sprite sprite)
    {
        guise.ThrowIfImpossible();
        DrawList.Add(CreateGuise(guise, sprite, SpriteInstance.Create(sprite)), sprite.PartOf);
    }

    /// <summary>Draws a mesh in a guise, such as one that is burning away, in place of the mesh itself.</summary>
    /// <param name="guise">What happens to the mesh.</param>
    /// <param name="mesh">The mesh. It must be closed, such as a box, because one can look into it through its holes.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible, or for the same reasons as when the mesh is drawn.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the mesh or texture was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the mesh or texture belongs to another run of the game.
    /// </exception>
    public void Draw(in Guise guise, in MeshInstance mesh)
    {
        guise.ThrowIfImpossible();
        DrawableCheck.ThrowIfWrong(mesh);
        DrawableCheck.ThrowIfUnusable(mesh.Mesh, device);
        DrawableCheck.ThrowIfUnusable(mesh.Texture, device);
        bool isSeeThrough = mesh.Mesh.IsSeeThrough || mesh.Texture.IsSeeThrough || mesh.Tint.Alpha < 1f;

        DrawList.Add(new GuiseInstance(guise, mesh.Texture, mesh.Layer)
        {
            IsMesh = true,
            Mesh = mesh,
            IsLit = mesh.IsLit,
            IsSolid = !isSeeThrough && GuiseInstance.HidesWhatIsBehind(guise.Form),
        });
    }

    /// <summary>Draws what of a sprite belongs to one piece of a broken figure, where that piece is now.</summary>
    /// <remarks>A sprite that has nothing of the piece is left out, so give all sprites of the figure for each piece.</remarks>
    /// <param name="piece">The piece, and how it has moved.</param>
    /// <param name="sprite">The sprite, as it was before the figure broke.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible, or for the same reasons as when the sprite is drawn.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the texture was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the texture belongs to another run of the game.
    /// </exception>
    public void Draw(in BrokenPiece piece, in Sprite sprite)
    {
        piece.ThrowIfImpossible();
        SpriteInstance instance = SpriteInstance.Create(sprite);
        PieceMovement movement = new(piece, instance, calmPose);

        if (movement.HasNothing)
        {
            return;
        }

        Guise border = new(GuiseForm.Dissolved)
        {
            Color = piece.SideColor,
            Heat = piece.SideHeat,
            Seed = piece.Pattern.Chance,
            Reach = MathF.Max(piece.Pattern.Size.X, piece.Pattern.Size.Y) / 2f,
            Look = piece.Look,
        };

        DrawList.Add(CreateGuise(border, sprite, movement.Move(instance)) with
        {
            Piece = piece,
            MiddleBeforeBreaking = movement.MiddleSeenFromSprite,
            RotationBeforeBreaking = sprite.PartOf is null ? sprite.Rotation : 0f,
        }, movement.Move(sprite.PartOf));
    }

    /// <summary>Draws a band along a way, such as the light behind something fast.</summary>
    /// <remarks>
    /// Call <see cref="UseCamera"/> before, because the band shows its broad side to the camera. A way needs at least two places. The frame does
    /// not keep the list.
    /// </remarks>
    /// <param name="ribbon">How it looks.</param>
    /// <param name="points">The way, from one end to the other.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of the numbers is not possible.
    /// </exception>
    public void Draw(in Ribbon ribbon, ReadOnlySpan<RibbonPoint> points)
    {
        ribbon.ThrowIfImpossible();

        foreach (ref readonly RibbonPoint point in points)
        {
            point.ThrowIfImpossible();
        }

        RibbonBuilder.Add(ribbon, points, calmPose, DrawList);
    }

    /// <summary>Lights the world around a place.</summary>
    /// <remarks>
    /// With a flat camera, the picture also needs <see cref="UseEffects"/>. With a perspective one, it needs <see cref="UseLight"/>.
    /// </remarks>
    /// <param name="lamp">The lamp.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when one of its numbers is not possible.
    /// </exception>
    public void Draw(in Lamp lamp)
    {
        lamp.ThrowIfImpossible();
        DrawList.Add(lamp);
    }

    /// <summary>Draws a sprite.</summary>
    /// <param name="sprite">The sprite to draw.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the sprite has no sheet, its region is not on the sheet, or one of its numbers is not finite.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the texture was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the texture belongs to another run of the game.
    /// </exception>
    public void Draw(in Sprite sprite)
    {
        if (FreeSpriteInstance.IsNeededFor(sprite))
        {
            FreeSpriteInstance free = FreeSpriteInstance.Create(sprite);
            sprite.Glow.ThrowIfImpossible();
            DrawableCheck.ThrowIfUnusable(sprite.Sheet.Texture, device);
            DrawList.Add(free, sprite.Sheet.Texture, sprite.Layer);
            return;
        }

        SpriteInstance instance = SpriteInstance.Create(sprite);
        sprite.Glow.ThrowIfImpossible();
        DrawableCheck.ThrowIfUnusable(sprite.Sheet.Texture, device);
        DrawList.Add(instance, sprite.Sheet.Texture, sprite.Layer, sprite.Glow, sprite.IsLit, sprite.PartOf);
    }

    /// <summary>Draws a mesh.</summary>
    /// <param name="mesh">The mesh to draw, with its texture and place in the world.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the mesh or texture is missing, a scale is below 0, or one of the numbers is not finite.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the mesh or texture was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the mesh or texture belongs to another run of the game.
    /// </exception>
    public void Draw(in MeshInstance mesh)
    {
        DrawableCheck.ThrowIfWrong(mesh);
        DrawableCheck.ThrowIfUnusable(mesh.Mesh, device);
        DrawableCheck.ThrowIfUnusable(mesh.Texture, device);
        DrawList.Add(mesh);
    }

    /// <summary>Draws a mesh at many places with one command.</summary>
    /// <param name="mesh">The mesh, with its texture and its places.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when something is missing or see-through, or when one of the numbers is not possible.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the mesh, the texture or the copies were freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when something belongs to another run of the game.
    /// </exception>
    public void Draw(in CopiedMesh mesh)
    {
        if (mesh.Mesh is null || mesh.Texture is null || mesh.Copies is null)
        {
            throw new ArgumentException(
                "The copied mesh has no mesh, no texture or no copies. Create it with new CopiedMesh(mesh, texture, copies).", nameof(mesh));
        }

        if (mesh.Mesh.IsSeeThrough || mesh.Texture.IsSeeThrough)
        {
            throw new ArgumentException(
                "Copied meshes are always solid, but this mesh or texture has see-through parts. Draw see-through things one by one with a "
                    + "MeshInstance.",
                nameof(mesh));
        }

        mesh.Sway?.ThrowIfImpossible();
        NumberCheck.ThrowIfNotPart(mesh.LightFromBehind, nameof(mesh.LightFromBehind));
        DrawableCheck.ThrowIfUnusable(mesh.Mesh, device);
        DrawableCheck.ThrowIfUnusable(mesh.Texture, device);
        DrawableCheck.ThrowIfUnusable(mesh.Copies, device);
        DrawList.Add(mesh, GetPose(mesh.Wind));
    }

    /// <summary>Draws grass.</summary>
    /// <param name="grass">The grass.</param>
    /// <param name="pushes">What goes through it, at most <see cref="Grass.MostPushes"/>. The frame does not keep the list.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when something is missing, when there are too many pushes, or when one of the numbers is not possible.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the field was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the field belongs to another run of the game.
    /// </exception>
    public void Draw(in Grass grass, ReadOnlySpan<GrassPush> pushes = default)
    {
        if (grass.Field is null || grass.Look is null)
        {
            throw new ArgumentException("The grass has no field or no look. Create it with new Grass(field, look).", nameof(grass));
        }

        if (pushes.Length > Grass.MostPushes)
        {
            throw new ArgumentException(
                $"There are {pushes.Length} things that push the grass, but the most is {Grass.MostPushes}. Choose the nearest ones.", nameof(pushes));
        }

        foreach (ref readonly GrassPush push in pushes)
        {
            push.ThrowIfImpossible();
        }

        DrawableCheck.ThrowIfUnusable(grass.Field, device);
        DrawList.Add(grass, GetPose(grass.Wind), pushes);
    }

    /// <summary>Draws a flag.</summary>
    /// <param name="flag">The flag.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the texture is missing, or when one of the numbers is not possible.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the texture was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the texture belongs to another run of the game.
    /// </exception>
    public void Draw(in Flag flag)
    {
        if (flag.Texture is null)
        {
            throw new ArgumentException("The flag has no texture. Create it with new Flag(texture, position, size).", nameof(flag));
        }

        NumberCheck.ThrowIfNotFinite(flag.Position, nameof(flag.Position));
        NumberCheck.ThrowIfNotAboveZero(flag.Size.X, nameof(flag.Size));
        NumberCheck.ThrowIfNotAboveZero(flag.Size.Y, nameof(flag.Size));
        NumberCheck.ThrowIfNotAboveZero(flag.Weight, nameof(flag.Weight));
        NumberCheck.ThrowIfNotPart(flag.LightFromBehind, nameof(flag.LightFromBehind));
        DrawableCheck.ThrowIfUnusable(flag.Texture, device);
        DrawList.Add(flag, GetPose(flag.Wind));
    }

    /// <summary>Draws a text in the world. It always faces the positive Z direction, like a sprite.</summary>
    /// <param name="text">The text to draw.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the font or content is missing, or one of the numbers is not possible.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the font does not have one of the characters.
    /// </exception>
    public void Draw(in Text text)
    {
        TextDrawer.Draw(this, text, isOnScreen: false);
    }

    /// <summary>Draws a sprite on top of the world, at a place on the screen that no camera changes.</summary>
    /// <remarks>
    /// Positions and sizes are in pixels, from the top left corner of the screen, with Y pointing down.
    /// <see cref="Core.InputState.MousePosition"/> and <see cref="Camera.WorldToScreen"/> use the same places. Work with
    /// <see cref="ScreenSize"/>, because every player's screen is different.<br/>
    /// Layers and Z decide what covers what on the screen, but nothing of the world ever covers it.
    /// </remarks>
    /// <param name="sprite">The sprite to draw.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the sprite has no sheet, its region is not on the sheet, or one of its numbers is not finite.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the texture was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the texture belongs to another run of the game.
    /// </exception>
    public void DrawOnScreen(in Sprite sprite)
    {
        ThrowIfPartOfFigure(sprite);
        SpriteInstance instance = CreateOnScreen(sprite);
        DrawableCheck.ThrowIfUnusable(sprite.Sheet.Texture, device);
        instance.Size = sprite.Size ?? instance.Size * sprite.Sheet.PixelsPerUnit;
        instance.Center.Y = -instance.Center.Y;
        AddToScreen(sprite, instance);
    }

    /// <summary>Draws a sprite on the screen, but only the part of it that is inside an area.</summary>
    /// <remarks>
    /// It is for lists that scroll and pictures in a view with a border. Everything else is as for <see cref="DrawOnScreen(in Sprite)"/>.
    /// </remarks>
    /// <param name="sprite">The sprite to draw. It cannot be turned or mirrored.</param>
    /// <param name="clip">The area in which it can be seen, in pixels.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the sprite is turned or mirrored, or for the same reasons as without an area.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when the texture was freed.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the texture belongs to another run of the game.
    /// </exception>
    public void DrawOnScreen(in Sprite sprite, ScreenArea clip)
    {
        ThrowIfPartOfFigure(sprite);
        SpriteInstance instance = CreateOnScreen(sprite);
        DrawableCheck.ThrowIfUnusable(sprite.Sheet.Texture, device);
        instance.Size = sprite.Size ?? instance.Size * sprite.Sheet.PixelsPerUnit;

        if (sprite.Rotation != 0f || instance.Size.X < 0f || instance.Size.Y < 0f)
        {
            throw new ArgumentException("A sprite that is turned or mirrored cannot be cut off at an area.", nameof(sprite));
        }

        if (instance.TryClip(clip))
        {
            instance.Center.Y = -instance.Center.Y;
            AddToScreen(sprite, instance);
        }
    }

    /// <summary>Draws a text on top of the world, at a place on the screen that no camera changes.</summary>
    /// <remarks>Positions and sizes are in pixels, like those of <see cref="DrawOnScreen(in Sprite)"/>.</remarks>
    /// <param name="text">The text to draw.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when the font or content is missing, or one of the numbers is not possible.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when the font does not have one of the characters.
    /// </exception>
    public void DrawOnScreen(in Text text)
    {
        TextDrawer.Draw(this, text, isOnScreen: true);
    }

    /// <summary>Draws something with a raised edge on top of the world, such as the frame of a menu, at a place on the screen that no camera changes.</summary>
    /// <remarks>
    /// Positions and sizes are in pixels, like those of <see cref="DrawOnScreen(in Sprite)"/>, and so are <see cref="Relief.LightPlace"/> and
    /// <see cref="Relief.Band"/>. Z goes toward the player.
    /// </remarks>
    /// <param name="relief">The thing.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when it has no look, when a sign is missing, or when one of its numbers is not possible.
    /// </exception>
    /// <exception cref="ShvlchckException">
    /// Thrown when there is no sign with this name.
    /// </exception>
    public void DrawOnScreen(in Relief relief)
    {
        Texture? texture = FindTexture(relief);
        ScreenDrawList.Add(ReliefInstance.From(relief.FlipUpright()), texture, relief.Layer);
    }

    /// <summary>Checks a sprite for the screen. Its line around it stays out, because <see cref="AddToScreen"/> adds it.</summary>
    private static SpriteInstance CreateOnScreen(in Sprite sprite)
    {
        if (sprite.Turn is not null)
        {
            throw new ArgumentException("A sprite on the screen cannot have a Turn. Use its Rotation, or draw it in the world.", nameof(sprite));
        }

        if (FreeSpriteInstance.IsNeededFor(sprite))
        {
            FreeSpriteInstance.ThrowIfImpossible(sprite);
        }

        return SpriteInstance.Create(sprite with { Outline = null });
    }

    /// <summary>Checks a relief, and gives the texture with its sign, or null when it has another shape.</summary>
    private Texture? FindTexture(in Relief relief)
    {
        relief.ThrowIfImpossible();

        if (relief.Look.Shape != ReliefShape.Sign)
        {
            return null;
        }

        Texture texture = relief.Signs!.Sheet.Texture;
        DrawableCheck.ThrowIfUnusable(texture, device);
        return texture;
    }

    private void AddToScreen(in Sprite sprite, in SpriteInstance instance)
    {
        if (FreeSpriteInstance.IsNeededFor(sprite))
        {
            ScreenDrawList.Add(FreeSpriteInstance.Create(sprite, instance), sprite.Sheet.Texture, sprite.Layer);
        }
        else
        {
            ScreenDrawList.Add(instance, sprite.Sheet.Texture, sprite.Layer);
        }
    }

    /// <summary>Makes the frame ready for a new picture.</summary>
    internal void Begin(float blend, ScreenSize screenSize)
    {
        Blend = blend;
        ScreenSize = screenSize;
        BackgroundColor = Color.Black;
        calmPose = new CameraPose(DefaultCamera, screenSize);
        shakeOffset = Vector2.Zero;
        zoom = 1f;
        LightPose = null;
        SkyPose = null;
        HazePose = null;
        EffectsPose = null;
        BrightLightPose = null;
        Surroundings = null;
        backgroundBlurPose = null;
        groundFogPose = null;
        sunbeamsPose = null;
        VisibleLooks = null;
        VisibleChange = null;
        ScreenPose = CreateScreenPose(screenSize);
        DrawList.Clear();
        ScreenDrawList.Clear();
        freedCountAtStart = device?.FreedCount ?? 0;
    }

    /// <summary>Notices mistakes that show only when the whole picture is known. The engine asks after the game has drawn.</summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the picture has lamps that cannot shine, something that cannot bend it, or water or glass that cannot be drawn.
    /// </exception>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when something on this picture no longer exists.
    /// </exception>
    internal void ThrowIfWrong()
    {
        ThrowIfStillTogether();
        ThrowIfSomethingWasFreed();
        ThrowIfLampsCannotShine();
        ThrowIfBendsAreAboveEffects();
        ThrowIfWaterCannotBeDrawn();
        ThrowIfGlassCannotBeDrawn();
    }

    /// <summary>Notices a texture or mesh that was drawn on this picture and then freed.</summary>
    /// <exception cref="ObjectDisposedException">
    /// Thrown when something on this picture no longer exists.
    /// </exception>
    internal void ThrowIfSomethingWasFreed()
    {
        // Looking through a whole picture takes time, and games almost never free anything while they draw.
        if (device is null || device.FreedCount == freedCountAtStart)
        {
            return;
        }

        DrawableCheck.ThrowIfSomethingWasFreed(DrawList);
        DrawableCheck.ThrowIfSomethingWasFreed(ScreenDrawList);

        if (VisibleChange is ChangePose change)
        {
            DrawableCheck.ThrowIfFreed(change.Before, "Keep the old picture until the change is over.");
        }
    }

    /// <summary>Stops a picture that shows itself. The graphics card cannot read what it is just drawing.</summary>
    internal void ThrowIfDrawnOnItself(Texture picture)
    {
        if (DrawList.Uses(picture) || ScreenDrawList.Uses(picture) || VisibleChange?.Before == picture)
        {
            throw new InvalidOperationException("A drawn picture cannot show itself. Draw it on another picture, or on the window.");
        }
    }

    private void ThrowIfStillTogether()
    {
        if (DrawList.IsTogether)
        {
            throw new InvalidOperationException("The picture is finished, but EndTogether was not called after BeginTogether.");
        }
    }

    private void ThrowIfLampsCannotShine()
    {
        if (DrawList.Lamps.IsEmpty)
        {
            return;
        }

        if (!IsInSpace)
        {
            ThrowIfFlatLampsCannotShine();
        }
        else if (LightPose is null)
        {
            throw new InvalidOperationException(
                "This picture has a lamp and a perspective camera but no light, so everything already shows its full colors. Call "
                    + "frame.UseLight(light), where light.Strength and light.AmbientStrength say how dark the world is without lamps.");
        }
    }

    private void ThrowIfFlatLampsCannotShine()
    {
        if (EffectsPose is null)
        {
            throw new InvalidOperationException(
                "This picture has a lamp but no effects, so the lamp lights nothing. Call frame.UseEffects(effects), where "
                    + "effects.LightColor says how dark the world is without lamps.");
        }

        foreach (ref readonly Lamp lamp in DrawList.Lamps)
        {
            if (lamp.IsCone)
            {
                throw new InvalidOperationException(
                    "This picture has a lamp with a Direction, but its camera is flat. A cone of light needs CameraView.Perspective. Leave "
                        + "out the Direction for a lamp that shines to all sides, or draw a picture of a cone with a Glow.");
            }
        }
    }

    /// <summary>Makes an edge wide enough to be seen, and lets a shape fade along with its thing.</summary>
    private Silhouette Fit(in Silhouette silhouette, Vector3 position, float alpha)
    {
        return silhouette with
        {
            Width = MathF.Max(silhouette.Width, 1f / FindPixelsPerUnit(position)),
            Color = silhouette.Color with { Alpha = silhouette.Color.Alpha * alpha },
        };
    }

    private static void ThrowIfPartOfFigure(in Sprite sprite)
    {
        if (sprite.PartOf is not null)
        {
            throw new ArgumentException("A sprite on the screen cannot be a part of a figure. Leave out PartOf, and draw the parts from back to front.", nameof(sprite));
        }
    }

    private GuiseInstance CreateGuise(in Guise guise, in Sprite sprite, in SpriteInstance instance)
    {
        sprite.Glow.ThrowIfImpossible();
        DrawableCheck.ThrowIfUnusable(sprite.Sheet.Texture, device);

        return new GuiseInstance(guise, sprite.Sheet.Texture, sprite.Layer)
        {
            Sprite = instance,
            Glow = sprite.Glow,
            IsLit = sprite.IsLit,
        };
    }

    /// <summary>Draws a weather in a flat view. <see cref="FlatWeather.Draw"/> has checked the camera already.</summary>
    internal void DrawWeather(FlatWeather weather)
    {
        weather.AddTo(DrawList.GetFlat(), Blend, FindFlatView());
    }

    /// <summary>Gives what the picture shows at Z 0: left, bottom, right and top. It is a little more, because the view can still be shaken.</summary>
    private Vector4 FindFlatView()
    {
        const float Room = 1f;
        CameraPose camera = CameraPose;
        float halfHeight = camera.ViewHeight / 2f;
        Vector3 right = Vector3.Abs(camera.Right) * (halfHeight * ScreenSize.AspectRatio);
        Vector3 up = Vector3.Abs(camera.Up) * halfHeight;
        Vector2 half = new(right.X + up.X + Room, right.Y + up.Y + Room);
        Vector2 middle = new(camera.Target.X, camera.Target.Y);
        return new Vector4(middle - half, middle.X + half.X, middle.Y + half.Y);
    }

    private void ThrowIfNotFlat(string what, string inSpace)
    {
        if (IsInSpace)
        {
            throw new InvalidOperationException(
                $"This picture has {what}, which is only for a flat view, but its camera is not flat. Call UseCamera with a flat camera before, "
                    + $"or use {inSpace} in a world with depth.");
        }
    }

    /// <summary>The layers above the effects are drawn straight on the window, and nothing can read that picture.</summary>
    private void ThrowIfBendsAreAboveEffects()
    {
        foreach (ref readonly GuiseInstance guise in DrawList.Guises)
        {
            if (guise.IsShimmer && guise.Layer > EffectsPose?.LastLayer)
            {
                throw new InvalidOperationException(
                    $"This picture has a shimmer on layer {guise.Layer}, but the effects end at layer {EffectsPose?.LastLayer}. Draw it on that "
                        + "layer or a lower one, or raise effects.LastLayer.");
            }
        }

        if (DrawList.Flat?.HighestWaterLayer is int waterLayer && waterLayer > EffectsPose?.LastLayer)
        {
            throw new InvalidOperationException(
                $"This picture has water on layer {waterLayer}, but the effects end at layer {EffectsPose?.LastLayer}. Draw it on that layer or a "
                    + "lower one, or raise effects.LastLayer.");
        }

        foreach (ref readonly Bend bend in DrawList.Bends)
        {
            if (bend.Layer > EffectsPose?.LastLayer)
            {
                throw new InvalidOperationException(
                    $"This picture has a bend on layer {bend.Layer}, but the effects end at layer {EffectsPose?.LastLayer}. Draw it on that "
                        + "layer or a lower one, or raise effects.LastLayer.");
            }
        }
    }

    private void ThrowIfWaterCannotBeDrawn()
    {
        foreach (ref readonly WaterInstance water in DrawList.Waters)
        {
            if (!IsInSpace)
            {
                throw new InvalidOperationException(
                    "This picture has water, but its camera is flat. Water needs CameraView.Perspective. In a flat world, draw a SideWater.");
            }

            if (water.Layer > EffectsPose?.LastLayer)
            {
                throw new InvalidOperationException(
                    $"This picture has water on layer {water.Layer}, but the effects end at layer {EffectsPose?.LastLayer}. Draw it on that "
                        + "layer or a lower one, or raise effects.LastLayer.");
            }
        }
    }

    private void ThrowIfGlassCannotBeDrawn()
    {
        if (!DrawList.HasGlass)
        {
            return;
        }

        if (!IsInSpace)
        {
            throw new InvalidOperationException(
                "This picture has glass, but its camera is flat. A material with a Clearness needs CameraView.Perspective. In a flat world, make "
                    + "the mesh see-through with an alpha in its Tint, and leave Clearness at 0.");
        }

        for (int index = 0; index < DrawList.Meshes.Length; index++)
        {
            int layer = DrawList.Meshes[index].Layer;

            if (DrawList.Materials[index].IsGlass && layer > EffectsPose?.LastLayer)
            {
                throw new InvalidOperationException(
                    $"This picture has glass on layer {layer}, but the effects end at layer {EffectsPose?.LastLayer}. Draw it on that layer or a "
                        + "lower one, or raise effects.LastLayer.");
            }
        }
    }

    private WindPose GetPose(Wind? wind)
    {
        return wind?.GetPose(Blend) ?? default;
    }

    private CameraPose CreateScreenPose(ScreenSize screenSize)
    {
        screenCamera.Target = new Vector3(screenSize.Width / 2f, -screenSize.Height / 2f, 0f);
        screenCamera.ViewHeight = screenSize.Height;
        return new CameraPose(screenCamera, screenSize.AspectRatio);
    }
}
