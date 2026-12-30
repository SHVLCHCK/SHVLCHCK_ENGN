// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Effects;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>A scene that is ready to be played: what has parts, what is only heard and how it echoes.</summary>
internal sealed class SceneShow
{
    /// <summary>Each effect has another number for chance, so that two lanterns do not flicker together.</summary>
    private const int ChanceBetweenEffects = 7;

    private readonly Actor[] actors;

    private SceneShow(EffectSceneFile scene, EffectFile main, Actor[] actors, IReadOnlyList<SceneSound> sounds, RoomValues? room, bool hasLamp)
    {
        Scene = scene;
        Main = main;
        this.actors = actors;
        Sounds = sounds;
        Room = room;
        HasLamp = hasLamp;
    }

    public EffectSceneFile Scene { get; }

    /// <summary>The effect for which the place is set up, with its controls used.</summary>
    public EffectFile Main { get; }

    /// <summary>The effects that are only heard and go on. The sound of the main effect is not among them.</summary>
    public IReadOnlyList<SceneSound> Sounds { get; }

    /// <summary>How sounds echo here, or null when the place says it.</summary>
    public RoomValues? Room { get; }

    public bool HasLamp { get; }

    /// <summary>The lamps that the crowd of the scene holds up, seen from the middle of the ground.</summary>
    public IReadOnlyList<Vector2> Lanterns { get; private init; } = [];

    /// <summary>How many of its effects have parts, which a player plays.</summary>
    public int ActorCount => actors.Length;

    /// <summary>Reads all effects of a scene.</summary>
    /// <param name="scene">A scene without problems.</param>
    /// <param name="library">The library that has its effects.</param>
    /// <param name="fit">Gives the style in which an effect is drawn here.</param>
    public static SceneShow Create(EffectSceneFile scene, EffectLibrary library, Func<ArtStyle, ArtStyle> fit)
    {
        List<Actor> actors = [];
        List<SceneSound> sounds = [];
        List<Vector2> lanterns = [];
        RoomValues? room = null;
        EffectFile? main = null;
        bool hasLamp = false;

        for (int index = 0; index < scene.Effects.Count; index++)
        {
            SceneEntry entry = scene.Effects[index];
            ShelfEffect effect = library.Find(entry.Effect)!;
            EffectFile file = EffectText.Adjust(effect.Contents, effect.File.Style);
            main ??= file;
            room = file.Room ?? room;

            // The sound of the main effect is played by the stage itself.
            if (index > 0 && file.Sound is not null)
            {
                sounds.Add(new SceneSound(file, entry.Volume ?? 1f));
            }

            // The parts of a thunderstorm are its lightning, which the weather starts.
            if (file.Parts is { Count: > 0 } && file.Weather?.Lightning is null)
            {
                bool hasLampPart = file.Parts.Any(part => part is LampPart);
                file = entry.Reach is float reach ? ChangeReach(file, reach) : file;
                Effect ready = new(file, fit(ArtStyle.Get(file.Style)));
                Vector3 place = new(entry.X ?? 0f, entry.Y ?? 0f, entry.Z ?? 0f);
                actors.Add(new Actor(ready, place, entry.At ?? 0f, entry.Every, (index + 1) * ChanceBetweenEffects));
                hasLamp |= hasLampPart;

                if (hasLampPart && scene.Crowd is not null && entry.Every is null)
                {
                    lanterns.Add(new Vector2(place.X, place.Y));
                }
            }
        }

        return new SceneShow(scene, main!, [.. actors], sounds, room, hasLamp) { Lanterns = lanterns };
    }

    /// <summary>Lets the lamps of an effect shine farther or less far. The file in the library stays as it is.</summary>
    private static EffectFile ChangeReach(EffectFile file, float share)
    {
        return file with { Parts = [.. file.Parts!.Select(part => part is LampPart lamp ? lamp with { Reach = lamp.Reach with { From = lamp.Reach.From * share, To = lamp.Reach.To * share } } : part)] };
    }

    /// <summary>Lets all of them begin again.</summary>
    public void Restart()
    {
        foreach (Actor actor in actors)
        {
            actor.Next = actor.At;
        }
    }

    /// <summary>Begins the effects whose time has come.</summary>
    /// <param name="player">What plays them.</param>
    /// <param name="seconds">How long the scene has played.</param>
    /// <param name="ground">The spot on the ground in the middle of the place.</param>
    /// <param name="chance">The number for chance of the stage.</param>
    public void Step(EffectPlayer player, float seconds, Vector3 ground, int chance)
    {
        foreach (Actor actor in actors)
        {
            if (seconds < actor.Next)
            {
                continue;
            }

            player.Start(actor.Effect, ground + actor.Place, chance + actor.ChanceAfter);
            actor.Next = actor.Every is float every ? actor.Next + every : float.PositiveInfinity;
        }
    }

    private sealed class Actor(Effect effect, Vector3 place, float at, float? every, int chanceAfter)
    {
        public Effect Effect { get; } = effect;

        public Vector3 Place { get; } = place;

        public float At { get; } = at;

        public float? Every { get; } = every;

        public int ChanceAfter { get; } = chanceAfter;

        public float Next { get; set; } = at;
    }
}

/// <summary>Something of a scene that is only heard.</summary>
/// <param name="File">The effect with its section "sound".</param>
/// <param name="Share">How loud it is compared with its file, from 0 to 1.</param>
internal readonly record struct SceneSound(EffectFile File, float Share);
