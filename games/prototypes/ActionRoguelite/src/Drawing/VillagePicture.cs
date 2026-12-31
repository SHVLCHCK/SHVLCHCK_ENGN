// 261231_code
// 261231_documentation
using Shvlchck.Audio;
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Engine;
using Shvlchck.Games.ActionRoguelite.Figures;
using Shvlchck.Games.ActionRoguelite.Files;
using Shvlchck.Games.ActionRoguelite.Rooms;
using Shvlchck.Games.ActionRoguelite.Village;
using Shvlchck.Graphics;
using Shvlchck.Particles;
using Shvlchck.SoundMaking;

namespace Shvlchck.Games.ActionRoguelite.Drawing;

/// <summary>Draws the village: its meadow, its houses, those who live there, and her. It never changes the rules.</summary>
internal sealed class VillagePicture
{
    /// <summary>Each of the villagers begins to breathe this much later than the one before.</summary>
    private const float ShareBetweenTwo = 0.382f;

    /// <summary>In tiles: how far feet push the grass aside.</summary>
    private const float PushedGrass = 0.55f;

    /// <summary>A number for the chance in effects that never end, so that every start of the game looks the same.</summary>
    private const int FirstChance = 1;

    /// <summary>In tiles: far things take the color of the horizon from here on, and have half of it there.</summary>
    private const float HazeStarts = 32f;
    private const float HazeHalf = 22f;

    private readonly VillageFile file;
    private readonly VillageMeadow meadow;
    private readonly VillageCamera camera;
    private readonly WorldEffects worldEffects = new();
    private readonly Sky sky = new() { Stars = new SkyStars(), Clouds = new SkyClouds() };
    private readonly Haze haze = new() { StartDistance = HazeStarts, HalfDistance = HazeHalf };
    private readonly FigurePainter painter;
    private readonly HeroineFigure heroine;
    private const float StepVolume = 0.3f;

    private readonly (string Word, Vector2 Place, PersonFigure Figure)[] villagers;
    private readonly PersonFigure landlord;
    private readonly Vector2 landlordPlace;
    private readonly GrassPush[] feet;
    private readonly (ModelMeshes Model, Vector3 Place, Quaternion Turn, bool Sways)[] scenery;

    /// <summary>For each building, its shape at each size, where 0 is the empty place. A frame must not make a new text to find one.</summary>
    private readonly ModelMeshes[][] places;
    private readonly EffectPlayer effects;
    private readonly EffectSounds sounds;
    private readonly SoundMaker maker;
    private readonly SoundRecipe step;
    private readonly SoundMixer mixer;
    private readonly EffectFeel feel;
    private readonly Effect[] lasting;
    private readonly PlayingEffect[] playing;
    private readonly Effect dust;
    private readonly Effect finished;
    private Light light;
    private int lightIndex;
    private float secondsUntilDust;
    private bool isRising;
    private VillageVisit? shownVisit;

    /// <param name="story">The Landlord who comes up for the story.</param>
    /// <param name="rules">What the village is.</param>
    /// <param name="look">How she looks.</param>
    /// <param name="shelf">The pictures.</param>
    /// <param name="models">The models.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="devices">What draws, sounds and vibrates.</param>
    public VillagePicture(StoryFile story, VillageRules rules, LookFile look, PictureShelf shelf, ModelShelf models, GameData data, GameDevices devices)
    {
        file = rules.File;
        GraphicsDevice graphics = devices.Graphics;
        meadow = new VillageMeadow(file.Ground, rules.Map, shelf, data, graphics);
        camera = new VillageCamera(file, VillageVisit.ToPlace(file.Start));
        light = LightEntry.CreateLight();
        painter = new FigurePainter(graphics);
        heroine = new HeroineFigure(look, FigureModel.Load(data, look.Heroine.Figure, look.Heroine.Movements, graphics));
        villagers =
        [
            .. file.Villagers.Select((villager, number) => (
                villager.Word,
                VillageVisit.ToPlace(villager.At),
                new PersonFigure(
                    villager.Look, FigureModel.Load(data, villager.Look.Figure, villager.Look.Movements, graphics), number * ShareBetweenTwo % 1f))),
        ];
        landlordPlace = VillageVisit.ToPlace(story.LandlordStandsAt);
        landlord = new PersonFigure(
            story.LandlordLook, FigureModel.Load(data, story.LandlordLook.Figure, story.LandlordLook.Movements, graphics), 0f);
        feet = [default, .. villagers.Select(villager => new GrassPush(RoomShapes.ToWorld(villager.Place), PushedGrass))];

        Dictionary<string, ModelMeshes> shapes = file.Scenery.Select(thing => thing.Model).Distinct().ToDictionary(name => name, models.Create);
        scenery =
        [
            .. file.Scenery.Select(thing => (
                shapes[thing.Model],
                RoomShapes.ToWorld(VillageVisit.ToPlace(thing.At)),
                Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(thing.Degrees ?? 0f)),
                thing.Sways == true)),
        ];
        ModelMeshes empty = models.Create(file.EmptyPlace);
        places = [.. file.Buildings.Select(building => (ModelMeshes[])[empty, .. building.Levels.Select(level => models.Create(level.Model))])];

        effects = new EffectPlayer(graphics, ParticleView.Space);
        effects.UseWind(meadow.Wind);
        maker = new SoundMaker(devices.Mixer);
        sounds = new EffectSounds(data, devices.Mixer, maker);
        step = SoundRecipe.Read(data, file.Sounds.Step);
        mixer = devices.Mixer;
        feel = new EffectFeel { CanFreeze = false, Vibration = devices.Vibration };
        lasting = [.. file.Effects.Select(effect => Read(effect.Effect))];
        playing = new PlayingEffect[lasting.Length];
        dust = Read(file.BuildEffects.Dust);
        finished = Read(file.BuildEffects.Finished);
        UseLight();

        Effect Read(string fileName)
        {
            Effect effect = Effect.Read(data, fileName, ArtStyle.Cartoon);
            effects.Prepare(effect);
            return effect;
        }
    }

    /// <summary>Whether the Landlord is drawn.</summary>
    public bool IsLandlordHere { get; private set; }

    /// <summary>The camera at the last step, which turns a click into a place on the ground.</summary>
    public Camera Camera => camera.GetCamera(1f);

    /// <summary>Which kind of light there is now.</summary>
    public LightEntry LightEntry => file.Lights[lightIndex].Light;

    /// <summary>Whether flashes, shaking and large movements are weak, because the player wants it.</summary>
    public bool IsCalm
    {
        get => effects.IsCalm;
        set => effects.IsCalm = value;
    }

    /// <summary>Goes to the next kind of light.</summary>
    public void ShowNextLight()
    {
        lightIndex = (lightIndex + 1) % file.Lights.Count;
        UseLight();
    }

    /// <summary>Moves all figures, the grass and the camera on by one step.</summary>
    /// <param name="visit">What happens in the village.</param>
    /// <param name="talker">The word for the villager who talks to her, or null.</param>
    /// <param name="seconds">How long the step is.</param>
    /// <param name="visit">What happens in the village.</param>
    /// <param name="talker">The word of who talks, or null.</param>
    /// <param name="seconds">How long the step is.</param>
    /// <param name="looks">Where the camera looks while the story is read, or null for her.</param>
    /// <param name="showsLandlord">Whether the Landlord stands by the well.</param>
    public void Step(VillageVisit visit, string? talker, float seconds, Vector2? looks = null, bool showsLandlord = false)
    {
        IsLandlordHere = showsLandlord;
        landlord.Step(landlordPlace, visit.Feet, RoomShapes.ToMap(-camera.Away), isTalking: false, seconds);
        Enter(visit);
        Vector2 toViewer = RoomShapes.ToMap(-camera.Away);

        foreach ((string word, Vector2 place, PersonFigure figure) in villagers)
        {
            figure.Step(place, visit.Feet, toViewer, word == talker, seconds);
        }

        heroine.Walk(visit.Feet, visit.PreviousFeet, visit.Heading, FindTool(visit), visit.Stay.Belongings, seconds);
        // Outside nothing echoes.
        mixer.Space.ListenerRoom = null;

        if (heroine.FootDown is not null)
        {
            maker.Play(step, StepVolume);
        }

        camera.Step(looks ?? visit.Feet, seconds);
        meadow.Step(seconds);
        sky.Seconds += seconds;
        ShowBuilding(visit, seconds);
        ShowLastingEffects(visit);
        effects.Step(seconds);
        feel.Step(seconds, effects.Wishes);
        sounds.Play(effects.Wishes);
    }

    /// <summary>Draws everything but the words.</summary>
    public void Draw(Frame frame, VillageVisit visit, float blend)
    {
        Enter(visit);
        Camera shown = camera.GetCamera(blend);
        worldEffects.DarkCorners = LightEntry.DarkCorners;
        worldEffects.Mood = LightEntry.CreateMood();
        frame.UseCamera(shown);
        frame.UseSky(sky);
        feel.Show(frame, blend, worldEffects);
        frame.UseHaze(haze);
        frame.UseLight(light);
        frame.UseEffects(worldEffects);

        Vector3 foot = RoomShapes.ToWorld(Vector2.Lerp(visit.PreviousFeet, visit.Feet, blend));
        feet[0] = new GrassPush(foot, PushedGrass);
        meadow.Draw(frame, feet);
        DrawLamps(frame, visit);

        foreach ((ModelMeshes model, Vector3 place, Quaternion turn, bool sways) in scenery)
        {
            model.Draw(frame, place, sways ? meadow.FindSway(place) * turn : turn);
        }

        DrawPlaces(frame, visit);
        FigureDrawing drawing = new(frame, camera.Away, shown, blend);

        foreach ((_, Vector2 place, PersonFigure figure) in villagers)
        {
            figure.Draw(drawing, painter, place);
        }

        heroine.Draw(drawing, painter, foot);

        if (IsLandlordHere)
        {
            landlord.Draw(drawing, painter, landlordPlace);
        }

        effects.Draw(frame, blend);
    }

    private void DrawLamps(Frame frame, VillageVisit visit)
    {
        foreach (VillageLamp lamp in file.Lamps)
        {
            if (IsThere(visit, lamp.Building, lamp.FromSize))
            {
                frame.Draw(new Lamp(lamp.Reach)
                {
                    Position = RoomShapes.ToWorld(VillageVisit.ToPlace(lamp.At), lamp.Height),
                    Color = lamp.Color,
                    Strength = lamp.Strength * LightEntry.TorchStrength,
                });
            }
        }
    }

    private void DrawPlaces(Frame frame, VillageVisit visit)
    {
        for (int number = 0; number < file.Buildings.Count; number++)
        {
            VillageBuilding building = file.Buildings[number];
            int level = visit.Stay.State.GetLevel(building.Name);
            float risen = visit.Rising == building.Name ? visit.RisenShare : 1f;

            // A new house grows out of the ground.
            places[number][level].Draw(frame, RoomShapes.ToWorld(VillageVisit.ToPlace(building.At)), Quaternion.Identity, MathF.Max(risen, 0.01f));
        }
    }

    /// <summary>Dust flies up around a house that rises, and paper when it stands.</summary>
    private void ShowBuilding(VillageVisit visit, float seconds)
    {
        bool wasRising = isRising;
        isRising = visit.Rising is not null && visit.RisenShare < 1f;

        if (visit.Rising is not string name || (!isRising && !wasRising))
        {
            return;
        }

        Vector3 place = RoomShapes.ToWorld(VillageVisit.ToPlace(visit.Stay.Rules.Find(name).At));

        if (!isRising)
        {
            _ = effects.Start(finished, place + Vector3.UnitZ);
            return;
        }

        secondsUntilDust = wasRising ? secondsUntilDust - seconds : 0f;

        if (secondsUntilDust <= 0f)
        {
            secondsUntilDust += file.BuildEffects.SecondsBetweenDust;
            _ = effects.Start(dust, place + Vector3.UnitZ);
        }
    }

    /// <summary>Smoke begins when there is a chimney.</summary>
    private void ShowLastingEffects(VillageVisit visit)
    {
        for (int number = 0; number < playing.Length; number++)
        {
            VillageEffect effect = file.Effects[number];
            bool isThere = IsThere(visit, effect.Building, effect.FromSize) && !(isRising && effect.Building == visit.Rising);

            if (isThere && !playing[number].IsPlaying)
            {
                playing[number] = effects.Start(lasting[number], RoomShapes.ToWorld(VillageVisit.ToPlace(effect.At), effect.Height), FirstChance + number);
                playing[number].Adjust(size: effect.Size);
            }
            else if (!isThere && playing[number].IsPlaying)
            {
                playing[number].End();
                playing[number] = default;
            }
        }
    }

    private static bool IsThere(VillageVisit visit, string? building, int? fromSize)
    {
        return building is null || visit.Stay.State.GetLevel(building) >= (fromSize ?? 1);
    }

    private void Enter(VillageVisit visit)
    {
        if (ReferenceEquals(visit, shownVisit))
        {
            return;
        }

        shownVisit = visit;
        effects.Clear();
        feel.Clear();
        Array.Clear(playing);
        isRising = false;
        heroine.Begin(visit.Feet, visit.Heading, FindTool(visit), visit.Stay.Belongings);
        camera.Arrive(visit.Feet, IsCalm);
    }

    private void UseLight()
    {
        VillageLight chosen = file.Lights[lightIndex];
        light = chosen.Light.CreateLight();
        sky.TopColor = chosen.SkyTop;
        sky.HorizonColor = chosen.Horizon;
        sky.GroundColor = chosen.Light.Background;
        sky.Stars!.Brightness = chosen.Stars;
        sky.Clouds!.Cover = chosen.Clouds;
        sky.Clouds.Color = chosen.CloudColor;
        haze.Color = chosen.Horizon;
    }

    private static string FindTool(VillageVisit visit)
    {
        return visit.Stay.Files.Heroine.Tools[visit.Stay.Belongings.ToolNumber].Name;
    }
}
