// 270102_code
// 270101_documentation
using System.Reflection;
using Shvlchck.Animation;
using Shvlchck.Audio;
using Shvlchck.Battles;
using Shvlchck.BattleViews;
using Shvlchck.CardCollections;
using Shvlchck.CardFaces;
using Shvlchck.CardMatches;
using Shvlchck.CardMatchViews;
using Shvlchck.CardOpponents;
using Shvlchck.CardTables;
using Shvlchck.Cards;
using Shvlchck.CardViews;
using Shvlchck.Cars;
using Shvlchck.ChaseCameras;
using Shvlchck.Conversations;
using Shvlchck.Core;
using Shvlchck.Courses;
using Shvlchck.Dragging;
using Shvlchck.Effects;
using Shvlchck.Enemies;
using Shvlchck.Fights;
using Shvlchck.FightViews;
using Shvlchck.Figures;
using Shvlchck.Finds;
using Shvlchck.Floating;
using Shvlchck.Graphics;
using Shvlchck.Grids;
using Shvlchck.Inventory;
using Shvlchck.InventoryViews;
using Shvlchck.JointedFigures;
using Shvlchck.LevelPlans;
using Shvlchck.Manuals;
using Shvlchck.MapRooms;
using Shvlchck.MapViews;
using Shvlchck.Menus;
using Shvlchck.Music;
using Shvlchck.Numbers;
using Shvlchck.PaintedPlaces;
using Shvlchck.Panels;
using Shvlchck.Particles;
using Shvlchck.Physics;
using Shvlchck.Placeholders;
using Shvlchck.Platforming;
using Shvlchck.Quests;
using Shvlchck.Races;
using Shvlchck.RaceViews;
using Shvlchck.Records;
using Shvlchck.Roads;
using Shvlchck.Roadsides;
using Shvlchck.SavedGames;
using Shvlchck.Scenes;
using Shvlchck.SoundMaking;
using Shvlchck.StoryMaps;
using Shvlchck.TileMaps;
using Shvlchck.Tips;
using Shvlchck.TopDown;
using Shvlchck.Traps;
using Shvlchck.TrapViews;
using Shvlchck.Travel;
using Shvlchck.TurnPlanning;
using Shvlchck.Voices;

namespace Shvlchck.Engine.Tests;

/// <summary>Guards the rules for what games can see. SDL3 can be replaced only if no game depends on it.</summary>
public sealed class PublicApiTests
{
    private const BindingFlags VisibleMembers =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly Assembly CoreLibrary = typeof(Color).Assembly;
    private static readonly Assembly PlatformLibrary = Assembly.Load("Shvlchck.Platform");
    private static readonly Assembly VideosLibrary = Assembly.Load("Shvlchck.Videos");
    private static readonly Assembly AudioLibrary = typeof(SoundMixer).Assembly;
    private static readonly Assembly GraphicsLibrary = typeof(Frame).Assembly;
    private static readonly Assembly EngineLibrary = typeof(Game).Assembly;
    private static readonly Assembly AnimationLibrary = typeof(AnimationSheet).Assembly;
    private static readonly Assembly ManualsLibrary = typeof(GameManual).Assembly;
    private static readonly Assembly MenusLibrary = typeof(MenuPainter).Assembly;
    private static readonly Assembly MusicLibrary = typeof(Song).Assembly;
    private static readonly Assembly PhysicsLibrary = typeof(PhysicsWorld).Assembly;
    private static readonly Assembly TileMapsLibrary = typeof(TileMap).Assembly;
    private static readonly Assembly TopDownLibrary = typeof(Walker).Assembly;
    private static readonly Assembly TravelLibrary = typeof(AreaJourney).Assembly;
    private static readonly Assembly SavedGamesLibrary = typeof(SaveSlots).Assembly;
    private static readonly Assembly ConversationsLibrary = typeof(Conversation).Assembly;
    private static readonly Assembly CardsLibrary = typeof(CardTable).Assembly;
    private static readonly Assembly CardMatchesLibrary = typeof(CardMatch).Assembly;
    private static readonly Assembly CardOpponentsLibrary = typeof(CardOpponent).Assembly;
    private static readonly Assembly CardCollectionsLibrary = typeof(CardSearch).Assembly;
    private static readonly Assembly CardFacesLibrary = typeof(CardPainter).Assembly;
    private static readonly Assembly CardMatchViewsLibrary = typeof(MatchShow).Assembly;
    private static readonly Assembly CardTablesLibrary = typeof(CardMatchTable).Assembly;
    private static readonly Assembly CardViewsLibrary = typeof(CardMovement).Assembly;
    private static readonly Assembly CarsLibrary = typeof(Car).Assembly;
    private static readonly Assembly ChaseCamerasLibrary = typeof(ChaseCamera).Assembly;
    private static readonly Assembly FloatingLibrary = typeof(FloatingBodies).Assembly;
    private static readonly Assembly ParticlesLibrary = typeof(ParticleCloud).Assembly;
    private static readonly Assembly EffectsLibrary = typeof(EffectPlayer).Assembly;
    private static readonly Assembly PaintedPlacesLibrary = typeof(PlaceShow).Assembly;
    private static readonly Assembly TipsLibrary = typeof(FirstTimeTips).Assembly;
    private static readonly Assembly PanelsLibrary = typeof(ToolScreen).Assembly;
    private static readonly Assembly RoadsLibrary = typeof(RoadBuilder).Assembly;
    private static readonly Assembly CoursesLibrary = typeof(CourseClock).Assembly;
    private static readonly Assembly RacesLibrary = typeof(Race).Assembly;
    private static readonly Assembly RaceViewsLibrary = typeof(RaceSigns).Assembly;
    private static readonly Assembly RoadsidesLibrary = typeof(RoadsidePlanner).Assembly;
    private static readonly Assembly DraggingLibrary = typeof(DragSettings).Assembly;
    private static readonly Assembly FiguresLibrary = typeof(FigurePicture).Assembly;
    private static readonly Assembly GridsLibrary = typeof(GridWays).Assembly;
    private static readonly Assembly TurnPlanningLibrary = typeof(TurnPlannerSettings).Assembly;
    private static readonly Assembly ScenesLibrary = typeof(SceneReader).Assembly;
    private static readonly Assembly VoicesLibrary = typeof(VoiceBank).Assembly;
    private static readonly Assembly SoundMakingLibrary = typeof(SoundMaker).Assembly;
    private static readonly Assembly FightsLibrary = typeof(Fight).Assembly;
    private static readonly Assembly EnemiesLibrary = typeof(EnemyGroup).Assembly;
    private static readonly Assembly BattlesLibrary = typeof(Battle).Assembly;
    private static readonly Assembly RecordsLibrary = typeof(GameRecords).Assembly;
    private static readonly Assembly FightViewsLibrary = typeof(FightView).Assembly;
    private static readonly Assembly MapViewsLibrary = typeof(MapGround).Assembly;
    private static readonly Assembly BattleViewsLibrary = typeof(BattlePicture).Assembly;
    private static readonly Assembly StoryMapsLibrary = typeof(StoryPerson).Assembly;
    private static readonly Assembly PlatformingLibrary = typeof(PlatformerCharacter).Assembly;
    private static readonly Assembly FindsLibrary = typeof(CarriedThings).Assembly;
    private static readonly Assembly QuestsLibrary = typeof(QuestLog).Assembly;
    private static readonly Assembly NumbersLibrary = typeof(NumberCounter).Assembly;
    private static readonly Assembly LevelPlansLibrary = typeof(LevelPlan).Assembly;
    private static readonly Assembly InventoryLibrary = typeof(ThingGrids).Assembly;
    private static readonly Assembly InventoryViewsLibrary = typeof(InventoryPage).Assembly;
    private static readonly Assembly JointedFiguresLibrary = typeof(JointedFigure).Assembly;
    private static readonly Assembly MapRoomsLibrary = typeof(RoomShapes).Assembly;
    private static readonly Assembly TrapsLibrary = typeof(DugHoles).Assembly;
    private static readonly Assembly TrapViewsLibrary = typeof(DugHolesPicture).Assembly;
    private static readonly Assembly PlaceholdersLibrary = typeof(PlaceholderPainters).Assembly;

    [Fact]
    public void PlatformLibraryShowsNothingToGames()
    {
        Assert.Empty(PlatformLibrary.GetExportedTypes());
    }

    [Fact]
    public void VideosLibraryShowsNothingToGames()
    {
        Assert.Empty(VideosLibrary.GetExportedTypes());
    }

    [Fact]
    public void NoPublicMemberUsesSdlOrPointers()
    {
        Assembly[] libraries =
        [
            CoreLibrary, AudioLibrary, PlatformLibrary, GraphicsLibrary, EngineLibrary, ManualsLibrary, MenusLibrary, MusicLibrary,
            PhysicsLibrary, AnimationLibrary, TileMapsLibrary, TopDownLibrary, TravelLibrary, SavedGamesLibrary, ConversationsLibrary,
            CarsLibrary, ChaseCamerasLibrary, FloatingLibrary, RoadsLibrary, ParticlesLibrary, GridsLibrary, TurnPlanningLibrary, DraggingLibrary,
            VoicesLibrary, ScenesLibrary, FiguresLibrary, PanelsLibrary, EffectsLibrary, SoundMakingLibrary,
            FightsLibrary, EnemiesLibrary, BattlesLibrary, FightViewsLibrary, MapViewsLibrary, BattleViewsLibrary, StoryMapsLibrary, PlatformingLibrary, RecordsLibrary, FindsLibrary, QuestsLibrary,
            NumbersLibrary, LevelPlansLibrary, InventoryLibrary, InventoryViewsLibrary, JointedFiguresLibrary, MapRoomsLibrary, TrapsLibrary, TrapViewsLibrary,
            CoursesLibrary, RacesLibrary, RaceViewsLibrary, RoadsidesLibrary, CardsLibrary, CardCollectionsLibrary, CardFacesLibrary, CardMatchesLibrary, CardMatchViewsLibrary, CardOpponentsLibrary, CardTablesLibrary, CardViewsLibrary, PaintedPlacesLibrary, TipsLibrary, PlaceholdersLibrary,
        ];

        IEnumerable<string> leaks =
            from type in libraries.SelectMany(library => library.GetExportedTypes())
            from usedType in GetTypesInSignatures(type).Append(type)
            where IsSdlOrPointer(usedType)
            select $"{type.FullName} uses {usedType.FullName}";

        Assert.Empty(leaks);
    }

    [Fact]
    public void LibrariesDependOnEachOtherInOneDirection()
    {
        Assert.Empty(GetEngineReferences(CoreLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(AudioLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(PlatformLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Platform"], GetEngineReferences(GraphicsLibrary));
        Assert.Equal(
            ["Shvlchck.Audio", "Shvlchck.Core", "Shvlchck.Graphics", "Shvlchck.Platform", "Shvlchck.Videos"],
            GetEngineReferences(EngineLibrary));

        // Only games know these, so a game carries only the ones that it uses.
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics"], GetEngineReferences(AnimationLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(ManualsLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics", "Shvlchck.Manuals"], GetEngineReferences(MenusLibrary));
        Assert.Equal(["Shvlchck.Audio", "Shvlchck.Core"], GetEngineReferences(MusicLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(PhysicsLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(TileMapsLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.TileMaps"], GetEngineReferences(TopDownLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(TravelLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(SavedGamesLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics", "Shvlchck.Menus"], GetEngineReferences(ConversationsLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Physics"], GetEngineReferences(CarsLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics", "Shvlchck.Physics"], GetEngineReferences(ChaseCamerasLibrary));
        Assert.Equal(["Shvlchck.Graphics", "Shvlchck.Physics"], GetEngineReferences(FloatingLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(RoadsLibrary));

        // The clock knows nothing of cars, because it also fits a ball and somebody who runs.
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(CoursesLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Roads"], GetEngineReferences(RoadsidesLibrary));
        Assert.Equal(["Shvlchck.Cars", "Shvlchck.Core", "Shvlchck.Courses", "Shvlchck.Physics", "Shvlchck.Roads"], GetEngineReferences(RacesLibrary));
        Assert.Equal(
            ["Shvlchck.Cars", "Shvlchck.Core", "Shvlchck.Courses", "Shvlchck.Graphics", "Shvlchck.Physics", "Shvlchck.Races", "Shvlchck.Roads"],
            GetEngineReferences(RaceViewsLibrary));

        // The rules of cards know nothing of pictures, and no library knows who drags a card. The opponent is apart, so that it sees no more of a
        // match than a game does.
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(CardsLibrary));
        Assert.Equal(["Shvlchck.Cards", "Shvlchck.Core"], GetEngineReferences(CardMatchesLibrary));
        Assert.Equal(["Shvlchck.CardMatches", "Shvlchck.Core"], GetEngineReferences(CardCollectionsLibrary));
        Assert.Equal(["Shvlchck.CardMatches", "Shvlchck.Cards", "Shvlchck.Core"], GetEngineReferences(CardOpponentsLibrary));
        Assert.Equal(["Shvlchck.Cards", "Shvlchck.Core", "Shvlchck.Graphics"], GetEngineReferences(CardViewsLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics"], GetEngineReferences(CardFacesLibrary));
        Assert.Equal(
            ["Shvlchck.Audio", "Shvlchck.CardMatches", "Shvlchck.CardViews", "Shvlchck.Cards", "Shvlchck.Core", "Shvlchck.Effects", "Shvlchck.Graphics", "Shvlchck.Particles"],
            GetEngineReferences(CardMatchViewsLibrary));
        Assert.Equal(
            [
                "Shvlchck.CardFaces", "Shvlchck.CardMatchViews", "Shvlchck.CardMatches", "Shvlchck.CardViews", "Shvlchck.Cards", "Shvlchck.Core",
                "Shvlchck.Dragging", "Shvlchck.Graphics", "Shvlchck.Music",
            ],
            GetEngineReferences(CardTablesLibrary));

        // A painted place knows no scene, and a tip knows no menu. The game connects them.
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics", "Shvlchck.Particles"], GetEngineReferences(PaintedPlacesLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(TipsLibrary));

        // The page with results in the menus takes plain lines, so neither needs the other.
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(RecordsLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics"], GetEngineReferences(ParticlesLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics", "Shvlchck.Manuals"], GetEngineReferences(PanelsLibrary));

        // An effect asks for sounds, and the game plays them.
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics", "Shvlchck.Particles"], GetEngineReferences(EffectsLibrary));
        Assert.Equal(["Shvlchck.Audio", "Shvlchck.Core", "Shvlchck.Effects"], GetEngineReferences(SoundMakingLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics"], GetEngineReferences(GridsLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(TurnPlanningLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(DraggingLibrary));
        Assert.Equal(["Shvlchck.Audio", "Shvlchck.Core"], GetEngineReferences(VoicesLibrary));

        // Fights work in any view, with enemies that a game moves in its own way.
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(FightsLibrary));
        Assert.Equal(
            ["Shvlchck.Core", "Shvlchck.Fights", "Shvlchck.TileMaps", "Shvlchck.TopDown"], GetEngineReferences(EnemiesLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Grids", "Shvlchck.TurnPlanning"], GetEngineReferences(BattlesLibrary));
        Assert.Equal(
            ["Shvlchck.Animation", "Shvlchck.Core", "Shvlchck.Graphics", "Shvlchck.TileMaps"], GetEngineReferences(MapViewsLibrary));
        Assert.Equal(
            ["Shvlchck.Audio", "Shvlchck.Core", "Shvlchck.Enemies", "Shvlchck.Fights", "Shvlchck.Graphics", "Shvlchck.MapViews", "Shvlchck.TileMaps"],
            GetEngineReferences(FightViewsLibrary));
        Assert.Equal(
            ["Shvlchck.Audio", "Shvlchck.Battles", "Shvlchck.Core", "Shvlchck.Graphics", "Shvlchck.Grids", "Shvlchck.MapViews", "Shvlchck.TileMaps"],
            GetEngineReferences(BattleViewsLibrary));
        Assert.Equal(
            ["Shvlchck.Conversations", "Shvlchck.Core", "Shvlchck.Finds", "Shvlchck.Quests", "Shvlchck.TileMaps"], GetEngineReferences(StoryMapsLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.TileMaps"], GetEngineReferences(PlatformingLibrary));

        // Chests, doors and quests draw nothing: the page with the quests in the menus takes plain lines.
        Assert.Equal(["Shvlchck.Core", "Shvlchck.SavedGames", "Shvlchck.TileMaps"], GetEngineReferences(FindsLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.SavedGames"], GetEngineReferences(QuestsLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(NumbersLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(LevelPlansLibrary));
        Assert.Equal(["Shvlchck.Core"], GetEngineReferences(InventoryLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Dragging", "Shvlchck.Graphics", "Shvlchck.Inventory", "Shvlchck.Menus"], GetEngineReferences(InventoryViewsLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics"], GetEngineReferences(JointedFiguresLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics", "Shvlchck.TileMaps"], GetEngineReferences(MapRoomsLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Enemies", "Shvlchck.Fights", "Shvlchck.TileMaps"], GetEngineReferences(TrapsLibrary));
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Effects", "Shvlchck.Graphics", "Shvlchck.MapRooms", "Shvlchck.TileMaps", "Shvlchck.Traps"], GetEngineReferences(TrapViewsLibrary));

        // Stand-ins can show everything that the spaces of Common Ground need. Nothing in the engine knows them, so a finished game leaves them out.
        Assert.Equal(
            [
                "Shvlchck.Audio", "Shvlchck.CardViews", "Shvlchck.Cards", "Shvlchck.Cars", "Shvlchck.Core", "Shvlchck.Enemies", "Shvlchck.FightViews", "Shvlchck.Fights",
                "Shvlchck.Graphics", "Shvlchck.MapRooms", "Shvlchck.Physics", "Shvlchck.Roads", "Shvlchck.TileMaps", "Shvlchck.TopDown",
            ],
            GetEngineReferences(PlaceholdersLibrary));

        // Scenes work without voices, music and figures, and figures work without scenes.
        Assert.Equal(["Shvlchck.Core", "Shvlchck.Graphics"], GetEngineReferences(FiguresLibrary));
        Assert.Equal(
            ["Shvlchck.Conversations", "Shvlchck.Core", "Shvlchck.Graphics", "Shvlchck.Menus", "Shvlchck.SavedGames"],
            GetEngineReferences(ScenesLibrary));
    }

    private static IEnumerable<string> GetEngineReferences(Assembly library)
    {
        return library.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith("Shvlchck.", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);
    }

    private static IEnumerable<Type> GetTypesInSignatures(Type type)
    {
        IEnumerable<Type> methodTypes = type.GetMethods(VisibleMembers)
            .Where(IsVisibleToGames)
            .SelectMany(method => method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType));

        IEnumerable<Type> constructorTypes = type.GetConstructors(VisibleMembers)
            .Where(IsVisibleToGames)
            .SelectMany(constructor => constructor.GetParameters().Select(parameter => parameter.ParameterType));

        IEnumerable<Type> fieldTypes = type.GetFields(VisibleMembers)
            .Where(field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly)
            .Select(field => field.FieldType);

        return methodTypes.Concat(constructorTypes).Concat(fieldTypes);
    }

    private static bool IsVisibleToGames(MethodBase method)
    {
        return method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;
    }

    private static bool IsSdlOrPointer(Type type)
    {
        return type.IsPointer
            || type.IsFunctionPointer
            || type == typeof(nint)
            || type == typeof(nuint)
            || type.Name.Contains("Sdl", StringComparison.OrdinalIgnoreCase);
    }
}
