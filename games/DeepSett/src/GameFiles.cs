using Shvlchck.Core;
using Shvlchck.Games.DeepSett.Animating;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Files;
using Shvlchck.Games.DeepSett.Talking;
using Shvlchck.Games.DeepSett.Traveling;
using Shvlchck.Games.DeepSett.Walking;
using Shvlchck.Graphics;

namespace Shvlchck.Games.DeepSett;

/// <summary>Everything that the data files say, read and checked. A development key reads them again while the game runs.</summary>
internal sealed record GameFiles(
    RunRules Rules,
    LevelCameraSettings Camera,
    LookFile Look,
    MenusFile Menus,
    TravelFile Travel,
    TalkFile Talk,
    IReadOnlyDictionary<string, ConversationFile> Conversations,
    AreaPictures Pictures,
    string FirstAreaFileName,
    string AreaFileName,
    string NextAreaFileName,
    Area Area,
    HeroFile Hero,
    HeroAnimations HeroAnimations,
    FigureFiles Figures)
{
    /// <param name="data">The game's data.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    /// <param name="areaFileName">The file of the area to be in, or null for the first one. When it is no longer there, it is the first one too.</param>
    /// <exception cref="ShvlchckException">Thrown when a file has a mistake. The message says where, and how to correct it.</exception>
    public static GameFiles Read(GameData data, int stepsPerSecond, string? areaFileName = null)
    {
        WalkFeel walk = data.Read(WalkFile.FileName, WalkFile.Format);
        LookFile look = data.Read(LookFile.FileName, LookFile.Format);
        AreaPictures pictures = AreaPictures.Read(data, look);
        IReadOnlyList<string> areaFiles = AreasFile.Read(data).Areas;
        int areaIndex = areaFiles.TakeWhile(file => file != areaFileName).Count() % areaFiles.Count;
        CheckExits(data, areaFiles);
        Area area = Area.Load(data, areaFiles[areaIndex], pictures);
        CheckRoom(area, areaFiles[areaIndex], walk, stepsPerSecond);
        CheckAnimationScreen(look.AnimationScreen);
        TravelFile travel = data.Read(TravelFile.FileName, TravelFile.Format);
        TalkFile talk = TalkFile.Read(data, pictures.Villagers);
        HeroFile hero = data.Read(HeroFile.FileName, HeroFile.Format);
        RunRules rules = new(walk, data.Read(FightFile.FileName, FightFile.Format), EnemiesFile.Read(data))
        {
            RestsWithinTiles = travel.RestsWithinTiles,
            TalksWithinTiles = talk.StartsWithinTiles,
        };

        return new GameFiles(
            rules,
            data.Read(CameraFile.FileName, CameraFile.Format),
            look,
            data.Read(MenusFile.FileName, MenusFile.Format),
            travel,
            talk,
            talk.ReadConversations(data, Playthrough.ListOwnFacts(areaFiles)),
            pictures,
            areaFiles[0],
            areaFiles[areaIndex],
            areaFiles[(areaIndex + 1) % areaFiles.Count],
            area,
            hero,
            HeroAnimations.Load(data, hero),
            FigureFiles.Load(data, look, area.Map.Marks.Select(mark => mark.Name).ToHashSet()));
    }

    /// <summary>Looks at all areas, and not only at the one to be in, because a player would come to a missing place much later.</summary>
    private static void CheckExits(GameData data, IReadOnlyList<string> areaFiles)
    {
        AreaLinks[] areas = [.. areaFiles.Distinct().Select(fileName =>
        {
            AreaFile file = data.Read(fileName, AreaFile.Format);
            return new AreaLinks(fileName, file.Exits ?? new Dictionary<string, AreaExit>(), [.. file.ListPlaces().Select(place => place.Name)]);
        })];

        if (ExitCheck.FindMistakes(data, areas, AreaFile.ExitsPath) is { Count: > 0 } mistakes)
        {
            string file = mistakes[0].FileName;
            throw DataMistake.In(file, mistakes.Where(mistake => mistake.FileName == file).Select(mistake => mistake.Message));
        }
    }

    private static void CheckRoom(Area area, string areaFile, WalkFeel walk, int stepsPerSecond)
    {
        foreach ((string name, AreaPlace place) in area.Places)
        {
            if (!new Walker(area.Map, walk, place.Feet, stepsPerSecond).HasRoom)
            {
                throw DataMistake.In(
                    WalkFile.FileName,
                    $"The box is too large for a place where the hero stands at first. Make 'box' smaller, or make room around the mark '{name}' "
                        + $"in {areaFile}.");
            }
        }
    }

    private static void CheckAnimationScreen(AnimationScreenLook look)
    {
        if (look.SmallPictures.Count != SeenSide.Main.Count)
        {
            throw DataMistake.In(
                LookFile.FileName,
                $"'animationScreen.smallPictures' has {look.SmallPictures.Count} places, but there are {SeenSide.Main.Count} sides: down, right, up and "
                    + "left. Name one place for each.");
        }

        if (look.Slownesses.Count == 0 || look.Slownesses.Any(slowness => slowness < 1))
        {
            throw DataMistake.In(LookFile.FileName, "'animationScreen.slownesses' needs at least one number, and none below 1. 1 is the usual speed.");
        }
    }
}
