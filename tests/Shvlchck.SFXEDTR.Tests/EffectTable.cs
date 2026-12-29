// 261229_code
// 261229_documentation
using System.Text;
using System.Text.Json;

namespace Shvlchck.SFXEDTR.Tests;

/// <summary>An effect of the library, as the table needs it.</summary>
internal sealed record TableEffect(string Id, string Name, string Theme, string Group);

/// <summary>What the files of a group cannot say about it: what it is for, what it costs and what it cannot do.</summary>
internal sealed record TableGroup(string Theme, string Group, string For, string Cost, string Cannot);

/// <summary>
/// Makes the table of all effects in the guide for AI agents. The effects, their names and their groups come from the files of the
/// library. What a group is for, what it costs and what it cannot do is written in <see cref="Groups"/>.
/// </summary>
internal static class EffectTable
{
    public const string Beginning = "<!-- effect table: made from the files of the library, see EffectTableTests -->";
    public const string End = "<!-- end of effect table -->";

    private const string SeeSounds = "#sounds-that-are-made-while-they-play";
    private const string NoParticles = "No particles";
    private const string WholePicture = "One or more passes over the whole picture";
    private const string EveryPixel = "No particles, but every pixel of it costs";
    private const string AFewVoices = "No particles. At most 8 of a kind at once";

    private static readonly (string Id, string Title)[] Themes =
    [
        ("hits", "Hits"),
        ("breakingAndChanging", "Breaking and changing"),
        ("fireAndBlasts", "Fire and blasts"),
        ("magicAndEnergy", "Magic and energy"),
        ("rewardsAndSigns", "Rewards and signs"),
        ("weatherAndSky", "Weather and sky"),
        ("water", "Water"),
        ("natureAndGround", "Nature and ground"),
        ("materials", "Materials"),
        ("lightAndMoods", "Light and moods"),
        ("screenAndSceneChanges", "Screen and scene changes"),
        ("sounds", "Sounds"),
    ];

    public static readonly IReadOnlyList<TableGroup> Groups =
    [
        new("hits", "Bullets", "Seeing where a shot goes", "52 particles, 2%", "Find what the bullet hits"),
        new("hits", "Comic hit", "Drawn-film drama at a hit", NoParticles, "Look right in a calm game. Calm effects leave it out"),
        new("hits", "Digging", "Something under or out of the ground", "108 particles, 10%", "Change the ground of the game"),
        new("hits", "Heavy hit", "A blow that stops the game for a moment", "40 particles, 34%", "Freeze a game that does not leave out its steps"),
        new("hits", "Hit on a figure", "A sign on the figure that was hit", NoParticles, "Work without a `FigureLook`"),
        new("hits", "Hit sparks", "What flies off the material that is hit", "43 particles, 5%", "Know the material. The game picks the effect"),
        new("hits", "Marks", "What stays after a hit", "55 particles, 2%", "Move along with a thing, and more than 64 at once unless the game asks for more"),
        new("hits", "Numbers and words", "Damage, healing and words", "43 particles, 15%", "Draw anything but numbers and short words, and need a font"),
        new("hits", "Shaking and flashes", "A felt knock", "39 particles, 38%", "Flash more than three times in a second"),
        new("hits", "Shots", "The muzzle and where a shell strikes", "110 particles, 98%", "Choose the weapon or hit"),
        new("hits", "Swings", "A crescent behind a blade", "68 particles, 11%", "Work without the game saying where the blade is"),
        new("hits", "Warning areas", "A hit that is announced", "0 particles, 30%", "Damage anybody when it fills"),

        new("breakingAndChanging", "Dissolving", "A thing that vanishes or appears", "109 particles, 24%", "Take it out of the rules. The game does that"),
        new("breakingAndChanging", "Hidden things", "What one should not or only barely see", "10 particles, 0%", "Hide a thing from the rules, only from the eye"),
        new("breakingAndChanging", "Shattering", "Things that break into pieces of themselves", "84 particles, 19%", "Break a mesh without a `BrokenMesh`"),
        new("breakingAndChanging", "Teleport and hologram", "A figure that jumps or is only light", "42 particles, 20%", "Move the figure. The game does that between"),

        new("fireAndBlasts", "Bending", "Heat and the wave of a blast", "14 particles, 36%", "Bend what is drawn above its layer"),
        new("fireAndBlasts", "Embers and ash", "A mood after or near a fire", "176 particles, 2%", "Set anything on fire"),
        new("fireAndBlasts", "Explosions", "Bombs, spells and pops", "141 particles, 319%", "Hurt anybody, or break real things"),
        new("fireAndBlasts", "Fire", "Flames that go on", "222 particles, 122%", "Spread. The game starts one effect for each place"),
        new("fireAndBlasts", "Fireworks", "Parties and finales", "541 particles, 5%", "Light a world by day"),
        new("fireAndBlasts", "Smoke", "Smoke, steam and dust", "43 particles, 98%", "Fill a room, or block sight in the rules"),

        new("magicAndEnergy", "Beams", "A ray that joins two places", "22 particles, 8%", "Stop at walls. The game says where it ends"),
        new("magicAndEnergy", "Black hole", "Matter that is pulled in", "58 particles, 112%", "Pull the things of the game. That is a rule of the game"),
        new("magicAndEnergy", "Charging up", "Gathering strength before a blow", "84 particles, 139%", "Move a figure or raise the stones of a real floor"),
        new("magicAndEnergy", "Conditions", "A state that stays on a figure", "46 particles, 27%", "Choose when it ends. The game calls `End`"),
        new("magicAndEnergy", "Flying magic", "Missiles that the game moves", "136 particles, 63%", "Aim or hit. The game moves it with `MoveTo` and ends it"),
        new("magicAndEnergy", "Healing and strength", "Good and bad changes to a figure", "26 particles, 70%", "Change a number of the game"),
        new("magicAndEnergy", "Ice", "Cold that freezes what it meets", "76 particles, 138%", "Slow anybody. That is a rule of the game"),
        new("magicAndEnergy", "Lightning", "A strike between places", "29 particles, 118%", "Pick who is hit"),
        new("magicAndEnergy", "Magic circles", "A mark on the ground for a spell", "57 particles, 72%", "Lie on a wall in 3D"),
        new("magicAndEnergy", "Portals", "A way into another place", "37 particles, 97%", "Carry anybody. The game does that"),
        new("magicAndEnergy", "Shields", "Protection that shows where it is hit", "108 particles, 103%", "Stop anything. That is a rule of the game"),

        new("rewardsAndSigns", "Celebration", "A win or a new level", "135 particles, 36%", "Draw the game's own letters. The words are plain text"),
        new("rewardsAndSigns", "Combo and countdown", "Counts and starting signals", "14 particles, 13%", "Keep the count. The game says the number with `Say` or stops the effect"),
        new("rewardsAndSigns", "Picking up", "A reward that flies to its counter", "13 particles, 6%", "Count. The game counts and says where the counter is"),
        new("rewardsAndSigns", "Shine", "Drawing the eye to a card", "3 particles, 68%", "Work in a world with depth"),
        new("rewardsAndSigns", "Treasure", "Something precious and a chest that opens", "48 particles, 38%", "Draw the chest. The game draws it and picks the moment"),

        new("weatherAndSky", "Fog and sunbeams", "Mist over a lake, fog that parts, and light that is seen in the air", "No particles. Passes over the picture at half its size", "Be seen in mirrors, or come from lamps"),
        new("weatherAndSky", "Fog in 2D", "Fog that lies on the ground of a flat level", "No particles. At most 0.1 milliseconds on a good graphics card", "Flow around walls"),
        new("weatherAndSky", "Rain and snow", "Drizzle, a downpour, hail, soft snow, a blizzard, falling ash and a thunderstorm", "No particles, but one for a bolt. Up to 0.6 milliseconds on a good graphics card", "Come in at the side of a roof, or play its sounds by itself"),
        new("weatherAndSky", "Rain and snow in 2D", "Drizzle, a downpour with lightning, soft snow and a blizzard for a flat level", "No particles, but one for a bolt. Hardly to be measured on a good graphics card", "Know the ledges. The game says where they are"),
        new("weatherAndSky", "Sky and haze", "A plain sky with its air, for a world with depth", "Nearly nothing", "Show clouds or the time"),
        new("weatherAndSky", "Sky at night", "Stars, northern lights and shooting stars", "Little. Northern lights cost the most", "Light the ground in the colors of the northern lights"),
        new("weatherAndSky", "Sky by day", "Noon, sunset, clouds, a rainbow and a whole day", "Little", "Rain by itself, or throw the shadows of clouds"),
        new("weatherAndSky", "Wind", "A breeze, gusts, a storm, a whirlwind and a sandstorm", "Whirlwind 421 particles, 138%. Sandstorm 171 particles, 342%. The others nearly nothing", "Move the things of the game. The rules ask the wind and do that"),

        new("water", "Lake", "A lake, a pond, a pool, puddles and light on the ground under water, in a world with depth", "No particles. The world is drawn a second time for the mirror", "Have waves, flow, or work with a flat camera. \"Seen from the side\" does"),
        new("water", "River", "Water that flows, and a waterfall", "143 particles, 75%", "Know its way. The game brings the line"),
        new("water", "Sea", "Waves up to the horizon", "No particles, but every pixel of the water costs", "Break on a beach"),
        new("water", "Seen from the side", "A calm pond, a stream, waves with splashes, and a view from under water, for a flat level", "No particles. Up to 0.4 milliseconds when water fills the view", "Let things float, or know who falls in. The game says it"),
        new("water", "Splash", "Something falls into water", "628 particles, 23%", "Make the ring. The game does that"),

        new("natureAndGround", "Dust and sparks", "Air that is alive in a quiet place", "91 particles, 4%", "Collide with anything but the ground"),
        new("natureAndGround", "Footprints and tracks", "Marks of shoes and wheels in snow, sand and mud, and trodden grass", "No particles. Under half a millisecond on a good graphics card", "Change the ground for the physics, or press by itself. The game says where a foot is"),
        new("natureAndGround", "Grass", "A meadow or dry grass that moves in the wind", "No particles. Under half a millisecond for a million blades on a good graphics card", "Know what pushes it, or stay down by itself. The game says both"),
        new("natureAndGround", "Slime and jelly", "Green slime, slime of lava, and jelly that wobbles, for a flat game", "No particles. Under 0.1 milliseconds", "Hurt anybody, or change the size that counts for hits"),

        new("materials", "Glass", "Clear, colored and frosted glass", EveryPixel, "Show its back, or throw a shadow"),
        new("materials", "Ground", "Gravel, grass, paving and soil, dry or wet", EveryPixel, "Have blades or stones that stand out at the edge"),
        new("materials", "Lava", "Lava that moves, and a crust with glowing cracks", "No particles, but it is the most expensive material", "Light anything. The game puts a lamp beside it"),
        new("materials", "Metal", "Polished, brushed and scratched metal, and gold", NoParticles, "Mirror what moves"),
        new("materials", "Wood and stone", "Varnished and raw wood, dry and wet stone", EveryPixel, "Change the outline of a thing"),

        new("lightAndMoods", "Bright light", "Dazzle in the dark and hot things", WholePicture, "Make a thing bright by itself. The game gives it `Glow`"),
        new("lightAndMoods", "Lamps and glow", "Small lights in a flat world", "35 particles, 4%", "Cast shadows"),
        new("lightAndMoods", "Lamps in 3D", "Lamps that light a world with depth", "170 particles, 14%", "Light a flat picture"),
        new("lightAndMoods", "Moods", "The light of a time of day", "Nearly nothing", "Replace the lamps of the game"),

        new("screenAndSceneChanges", "Background blur", "Guiding the eye to what is near or far", WholePicture, "Blur one figure and keep another sharp at the same distance"),
        new("screenAndSceneChanges", "Old screens", "A look of an old picture", WholePicture, "Leave texts alone when its file covers them"),
        new("screenAndSceneChanges", "On the lens", "Weather on the camera", WholePicture, "Leave every pixel of pixel art whole"),
        new("screenAndSceneChanges", "Scene changes", "From one scene to the next", WholePicture, "Hold the game still. The game does that with `IsOver`"),
        new("screenAndSceneChanges", "Views", "A look through something", WholePicture, "Keep texts clear when its file covers them"),

        new("sounds", "Blasts that are heard", "Bangs from small to far away", AFewVoices, "Hurt anybody or shake the view. The game does that"),
        new("sounds", "Drops that are heard", "Single drops in a cave, at a tap or after rain", AFewVoices, "Ring where a drop is seen to fall. The game does that"),
        new("sounds", "Filters", "Behind a wall, under water, on a radio and on a telephone", "No particles. One filter", "Know where the wall or the water is. The game says it"),
        new("sounds", "Fire that is heard", "Fires from a torch to a burning house", AFewVoices, "Be louder near a fire that is seen unless the game gives it a place"),
        new("sounds", "Hits that are heard", "Blows on wood, stone, metal, glass, water and something soft", AFewVoices, "Know the material. The game picks the sound"),
        new("sounds", "Magic that is heard", "Spells that glitter, sink or heal", AFewVoices, "Cast anything. The game does that"),
        new("sounds", "Rain that is heard", "Rain on earth, leaves, cloth, tin, wood and water", AFewVoices, "Know what it falls on. The game picks the sound"),
        new("sounds", "Rewards that are heard", "Short tunes for good news and wins", AFewVoices, "Be a song. The Soundtrack Editor makes those"),
        new("sounds", "Rockets that are heard", "Whistling and hissing before a bang", AFewVoices, "Bang by itself. The game plays a blast after it"),
        new("sounds", "Rooms", "The echo of a room, a church, a cave, a corridor or a forest", "No particles. One echo, for the room of the listener", "Know the walls. The game says who is in which room"),
        new("sounds", "Running water that is heard", "A trickle, a stream, rapids and a wide river", AFewVoices, "Follow a river on the screen. The game gives it places"),
        new("sounds", "Sounds that move", "A bee, a car that passes and thunder that comes late", AFewVoices, "Follow a figure by itself. The game moves it"),
        new("sounds", "Steps", "Steps on the ground that the game names", AFewVoices, "Know the ground or the moment of a step. The game says both"),
        new("sounds", "Swings that are heard", "A blade, an axe or a rope that pushes the air", AFewVoices, "Hit. The game plays a hit too"),
        new("sounds", "Thunder", "Thunder that is near or far away", AFewVoices, "Flash. The game shows the lightning first"),
        new("sounds", "Waves that are heard", "Small waves on a shore up to a storm", AFewVoices, "Break where a wave is seen"),
        new("sounds", "Wind that is heard", "A breeze, a howling wind and a storm", AFewVoices, "Bend the grass. The wind of the engine does that"),
    ];

    /// <summary>Reads what the table needs of every effect in the library.</summary>
    /// <param name="libraryFolder">The folder with the effects.</param>
    public static IReadOnlyList<TableEffect> ReadEffects(string libraryFolder)
    {
        List<TableEffect> effects = [];

        foreach (string path in Directory.EnumerateFiles(libraryFolder, "*.json", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            using JsonDocument file = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement root = file.RootElement;
            effects.Add(new TableEffect(
                Path.GetFileNameWithoutExtension(path),
                root.GetProperty("name").GetString()!,
                root.GetProperty("theme").GetString()!,
                root.GetProperty("group").GetString()!));
        }

        return effects;
    }

    /// <summary>Makes the part of the guide between <see cref="Beginning"/> and <see cref="End"/>, with both lines.</summary>
    /// <param name="effects">All effects of the library.</param>
    public static string Write(IReadOnlyList<TableEffect> effects)
    {
        int heard = effects.Count(effect => effect.Theme == "sounds");
        StringBuilder text = new();
        text.Append(Beginning).Append('\n');
        text.Append($"The library has {effects.Count} effects. {effects.Count - heard} of them are seen, and [{heard} are only heard]({SeeSounds}). ");
        text.Append("The cost is what the heaviest effect of a group had in the air at once, and how much of the view it painted, as ");
        text.Append("the editor shows it under the view. A group with no particles costs little: its parts are shapes, words and changes ");
        text.Append("to a figure. A look of the whole picture costs one or more passes over all of it, so use few at once. The sentence that says ");
        text.Append("what one effect is for is listed by the `effects` command, and [Play an effect from the library](#play-an-effect-from-the-library) ");
        text.Append("shows a tested game that uses one.\n");

        foreach ((string theme, string title) in Themes)
        {
            text.Append($"\n#### {title}\n\n");
            text.Append("| Group | Effects | For | Cost at most | It cannot |\n|---|---|---|---|---|\n");

            foreach (TableGroup group in Groups.Where(group => group.Theme == theme).OrderBy(group => group.Group, StringComparer.Ordinal))
            {
                string names = string.Join(", ", effects
                    .Where(effect => effect.Theme == group.Theme && effect.Group == group.Group)
                    .OrderBy(effect => effect.Id, StringComparer.Ordinal)
                    .Select(effect => $"{effect.Name} (`{effect.Id}`)"));
                text.Append($"| {group.Group} | {names} | {group.For} | {group.Cost} | {group.Cannot} |\n");
            }
        }

        return text.Append(End).ToString();
    }
}
