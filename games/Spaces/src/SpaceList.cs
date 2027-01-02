// 270101_code
// 261231_documentation
using Shvlchck.Games.Spaces.Cards.CardsWithPowers;
using Shvlchck.Games.Spaces.Cards.CountingCards;
using Shvlchck.Games.Spaces.Cards.DeckAndHand;
using Shvlchck.Games.Spaces.Effects;
using Shvlchck.Games.Spaces.Fights.FromAbove;
using Shvlchck.Games.Spaces.Fights.FromTheSide;
using Shvlchck.Games.Spaces.Fights.InA3dRoom;
using Shvlchck.Games.Spaces.Fights.OnAGrid;
using Shvlchck.Games.Spaces.Figures.FinishedPictures;
using Shvlchck.Games.Spaces.Figures.WithJoints;
using Shvlchck.Games.Spaces.Hearing.Music;
using Shvlchck.Games.Spaces.Hearing.SoundsFromAPlace;
using Shvlchck.Games.Spaces.Hearing.Voices;
using Shvlchck.Games.Spaces.Levels.LevelsThatChange;
using Shvlchck.Games.Spaces.Levels.MapsFromTiles;
using Shvlchck.Games.Spaces.Levels.RoomsIn3d;
using Shvlchck.Games.Spaces.LightAndWeather.LampsAndNight;
using Shvlchck.Games.Spaces.LightAndWeather.Materials;
using Shvlchck.Games.Spaces.LightAndWeather.SkyAndWeather;
using Shvlchck.Games.Spaces.LightAndWeather.Water;
using Shvlchck.Games.Spaces.Menus.ButtonsForEditors;
using Shvlchck.Games.Spaces.Menus.SavingAndBestResults;
using Shvlchck.Games.Spaces.Menus.SettingsAndKeys;
using Shvlchck.Games.Spaces.Moving.BetweenAreas;
using Shvlchck.Games.Spaces.Moving.FromAbove;
using Shvlchck.Games.Spaces.Moving.RunAndJump;
using Shvlchck.Games.Spaces.Physics.BallsAndPlatforms;
using Shvlchck.Games.Spaces.Physics.Floating;
using Shvlchck.Games.Spaces.QuestsAndThings.BagAndThingsToWear;
using Shvlchck.Games.Spaces.QuestsAndThings.QuestsKeysAndChests;
using Shvlchck.Games.Spaces.QuestsAndThings.Upgrades;
using Shvlchck.Games.Spaces.Racing.ARace;
using Shvlchck.Games.Spaces.Racing.Driving;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Games.Spaces.Story.FirstTimeTips;
using Shvlchck.Games.Spaces.Story.LargePeople;
using Shvlchck.Games.Spaces.Story.PaintedPlaces;
using Shvlchck.Games.Spaces.Story.Talking;
using Shvlchck.Games.Spaces.TheComputersTurn.Planning;
using Shvlchck.Games.Spaces.TheComputersTurn.WhatEachSideHasSeen;
using Shvlchck.Games.Spaces.TheCrowd;

namespace Shvlchck.Games.Spaces;

/// <summary>
/// All spaces of the game, also those that are still missing. The map draws itself from this list, so a new space needs only its line here.
/// </summary>
/// <remarks>
/// An entry with a function at its end is built. One without is missing, and the map draws it dashed. The name says where everything is:
/// <c>fights/from-above</c> has its code in <c>src/Fights/FromAbove</c> and its data in <c>src/data/fights/from-above</c>.
/// </remarks>
internal static class SpaceList
{
    public static IReadOnlyList<SpaceEntry> All { get; } =
    [
        new("moving", "Moving", "Walk, run and jump, and go from one area to another.")
        {
            Subspaces =
            [
                new("moving/from-above", "From above", "Walk in all directions. A small block finds its way to you.", tools => new FromAboveSpace(tools)),
                new("moving/run-and-jump", "Run and jump", "Seen from the side, with slopes and ledges.", tools => new RunAndJumpSpace(tools)),
                new("moving/between-areas", "Between areas", "Colored tiles lead into other areas.", tools => new BetweenAreasSpace(tools)),
                new("moving/climb-and-swim", "Climb and swim", "Ladders, ropes and water."),
            ],
        },
        new("fights", "Fights", "Attacks, enemies and everything between them.")
        {
            Subspaces =
            [
                new("fights/from-above", "From above", "Sword, arrow, fireball and lightning against red blocks.", tools => new FightFromAboveSpace(tools)),
                new("fights/from-the-side", "From the side", "The same attacks while you run and jump.", tools => new FightFromTheSideSpace(tools)),
                new("fights/on-a-grid", "On a grid", "A battle in turns, tile by tile.", tools => new GridFightSpace(tools)),
                new("fights/in-a-3d-room", "In a 3D room", "A fight in a room with walls and light.", tools => new RoomFightSpace(tools)),
                new("fights/in-turns-without-a-map", "In turns without a map", "Two rows that take turns."),
            ],
        },
        new("quests-and-things", "Quests and things", "Goals, keys, chests and what you carry.")
        {
            Subspaces =
            [
                new(
                    "quests-and-things/quests-keys-and-chests",
                    "Quests, keys and chests",
                    "A quest leads you to a key, a door and a chest.",
                    tools => new QuestSpace(tools)),
                new("quests-and-things/bag-and-things-to-wear", "Bag and things to wear", "Put things into a bag, and wear them.", tools => new BagSpace(tools)),
                new("quests-and-things/upgrades", "Upgrades", "Things that make you stronger.", tools => new UpgradesSpace(tools)),
                new("quests-and-things/shops", "Shops", "Buy and sell."),
            ],
        },
        new("story", "Story", "People who talk, and places that tell something.")
        {
            Subspaces =
            [
                new("story/talking", "Talking", "Conversations with choices.", tools => new TalkSpace(tools)),
                new("story/large-people", "Large people", "People who fill the picture while they speak.", tools => new PeopleSpace(tools)),
                new("story/painted-places", "Painted places", "Whole pictures as places.", tools => new TourSpace(tools)),
                new("story/first-time-tips", "First-time tips", "Help that shows only once.", tools => new TipsSpace(tools)),
            ],
        },
        new("cards", "Cards", "Decks, hands and rules for cards.")
        {
            Subspaces =
            [
                new("cards/deck-and-hand", "Deck and hand", "Shuffle, deal, and drag cards.", tools => new DeckAndHandSpace(tools)),
                new("cards/counting-cards", "Counting cards", "Games such as Blackjack, where cards are numbers.", tools => new CountingSpace(tools)),
                new("cards/cards-with-powers", "Cards with powers", "A match in which every card has rules of its own.", tools => new CardMatchSpace(tools)),
            ],
        },
        new("racing", "Racing", "Cars and roads.")
        {
            Subspaces =
            [
                new("racing/driving", "Driving", "A car on a road, with a camera behind it.", tools => new DrivingSpace(tools)),
                new("racing/a-race", "A race", "Laps, opponents and a finish line.", tools => new RaceSpace(tools)),
            ],
        },
        new("physics", "Physics", "Things that fall, roll and float.")
        {
            Subspaces =
            [
                new("physics/balls-and-platforms", "Balls and platforms", "Balls that roll over moving platforms.", tools => new BallsSpace(tools)),
                new("physics/floating", "Floating", "A boat and crates on waves.", tools => new FloatingSpace(tools)),
                new("physics/turning-obstacles", "Turning obstacles", "Obstacles that turn and push."),
            ],
        },
        new("levels", "Levels", "Ways to make the places of a game.")
        {
            Subspaces =
            [
                new("levels/maps-from-tiles", "Maps from tiles", "A map that is drawn as text.", tools => new TilesSpace(tools)),
                new("levels/rooms-in-3d", "Rooms in 3D", "Rooms with walls from the same text.", tools => new RoomSpace(tools)),
                new("levels/levels-that-change", "Levels that change", "Rooms that are different each time.", tools => new PlanSpace(tools)),
            ],
        },
        new("light-and-weather", "Light and weather", "What the world looks like.")
        {
            Subspaces =
            [
                new("light-and-weather/lamps-and-night", "Lamps and night", "Lamps in a dark place.", tools => new LampsSpace(tools)),
                new("light-and-weather/sky-and-weather", "Sky and weather", "Sun, clouds, rain and snow.", tools => new SkySpace(tools)),
                new("light-and-weather/water", "Water", "A lake, a river and a waterfall.", tools => new WaterSpace(tools)),
                new("light-and-weather/materials", "Materials", "Metal, wood, stone and glass.", tools => new MaterialsSpace(tools)),
            ],
        },
        new("figures", "Figures", "People and animals that move.")
        {
            Subspaces =
            [
                new("figures/finished-pictures", "Finished pictures", "Figures that are drawn picture by picture.", tools => new PicturesSpace(tools)),
                new("figures/with-joints", "With joints", "Figures whose parts move.", tools => new JointsSpace(tools)),
            ],
        },
        new("sound", "Sound", "Everything that can be heard.")
        {
            Subspaces =
            [
                new("sound/music", "Music", "Music that follows the game.", tools => new MusicSpace(tools)),
                new("sound/sounds-from-a-place", "Sounds from a place", "Sounds that come from somewhere.", tools => new PlacesSpace(tools)),
                new("sound/voices", "Voices", "Voices that the engine makes.", tools => new VoicesSpace(tools)),
            ],
        },
        new("the-computers-turn", "The computer's turn", "An opponent that thinks.")
        {
            Subspaces =
            [
                new("the-computers-turn/planning", "Planning", "The computer chooses the best move.", tools => new PlanningSpace(tools)),
                new("the-computers-turn/what-each-side-has-seen", "What each side has seen", "Nobody knows more than they saw.", tools => new HiddenGameSpace(tools)),
            ],
        },
        new("menus", "Menus", "Everything around a game.")
        {
            Subspaces =
            [
                new("menus/settings-and-keys", "Settings and keys", "Volumes, text size, and your own keys.", tools => new SettingsSpace(tools)),
                new("menus/saving-and-best-results", "Saving and best results", "Saved games and lists of results.", tools => new SavingSpace(tools)),
                new("menus/buttons-for-editors", "Buttons for editors", "Buttons, sliders and text fields.", tools => new ButtonsSpace(tools)),
            ],
        },
        new("the-crowd", "The crowd", "One busy space with hundreds of blocks.", tools => new CrowdSpace(tools)),
        new("effects", "Effects", "Fire, smoke, sparks and explosions.", tools => new EffectsSpace(tools)),
    ];

    /// <summary>Every space and every subspace, each space before its subspaces.</summary>
    public static IEnumerable<SpaceEntry> Everything => All.SelectMany(space => space.Subspaces.Prepend(space));

    /// <summary>Finds the space or subspace with a name, or gives null.</summary>
    public static SpaceEntry? Find(string name)
    {
        return Everything.FirstOrDefault(space => space.Name == name);
    }
}
