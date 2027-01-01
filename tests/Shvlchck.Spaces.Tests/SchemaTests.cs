// 270101_code
// 261231_documentation
using Shvlchck.Games.Spaces.Cards.CountingCards;
using Shvlchck.Games.Spaces.Cards.DeckAndHand;
using Shvlchck.Games.Spaces.Effects;
using Shvlchck.Games.Spaces.Fights.FromAbove;
using Shvlchck.Games.Spaces.Fights.FromTheSide;
using Shvlchck.Games.Spaces.Fights.InA3dRoom;
using Shvlchck.Games.Spaces.Fights.OnAGrid;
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
using Shvlchck.Games.Spaces.Map;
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
using Shvlchck.Tests.Shared;
using FigurePicturesFile = Shvlchck.Games.Spaces.Figures.FinishedPictures.PicturesFile;
using PlainPicturesFile = Shvlchck.Games.Spaces.Art.PicturesFile;

namespace Shvlchck.Spaces.Tests;

public sealed class SchemaTests
{
    /// <summary>When a record for a data file changes, this fails and says how to save its schema again.</summary>
    [Fact]
    public void TheSavedSchemasAreCurrent()
    {
        const string Folder = "games/Spaces/src/schemas";
        SavedSchema.AssertAreCurrent(
            (MenusFile.Format.CreateSchema(), $"{Folder}/menus.schema.json"),
            (MapLook.Format.CreateSchema(), $"{Folder}/map.schema.json"),
            (BlocksLook.Format.CreateSchema(), $"{Folder}/blocks.schema.json"),
            (FromAboveFile.Format.CreateSchema(), $"{Folder}/from-above.schema.json"),
            (RunAndJumpFile.Format.CreateSchema(), $"{Folder}/run-and-jump.schema.json"),
            (BetweenAreasFile.Format.CreateSchema(), $"{Folder}/between-areas.schema.json"),
            (AreaFile.Format.CreateSchema(), $"{Folder}/area.schema.json"),
            (FightFromAboveFile.Format.CreateSchema(), $"{Folder}/fight-from-above.schema.json"),
            (QuestFile.Format.CreateSchema(), $"{Folder}/quest-map.schema.json"),
            (RoomsLook.Format.CreateSchema(), $"{Folder}/rooms.schema.json"),
            (PlainPicturesFile.Format.CreateSchema(), $"{Folder}/plain-pictures.schema.json"),
            (FightFromTheSideFile.Format.CreateSchema(), $"{Folder}/side-fight.schema.json"),
            (GridFightFile.Format.CreateSchema(), $"{Folder}/grid-fight.schema.json"),
            (RoomFightFile.Format.CreateSchema(), $"{Folder}/room-fight.schema.json"),
            (BagFile.Format.CreateSchema(), $"{Folder}/bag-map.schema.json"),
            (UpgradesFile.Format.CreateSchema(), $"{Folder}/upgrades.schema.json"),
            (TalkFile.Format.CreateSchema(), $"{Folder}/talk.schema.json"),
            (PeopleFile.Format.CreateSchema(), $"{Folder}/people.schema.json"),
            (TourFile.Format.CreateSchema(), $"{Folder}/painted-places-tour.schema.json"),
            (TipsSpaceFile.Format.CreateSchema(), $"{Folder}/first-time-tips.schema.json"),
            (TilesFile.Format.CreateSchema(), $"{Folder}/tiles.schema.json"),
            (RoomFile.Format.CreateSchema(), $"{Folder}/room.schema.json"),
            (PlanFile.Format.CreateSchema(), $"{Folder}/plan.schema.json"),
            (FigurePicturesFile.Format.CreateSchema(), $"{Folder}/pictures.schema.json"),
            (JointsFile.Format.CreateSchema(), $"{Folder}/joints.schema.json"),
            (PlanningFile.Format.CreateSchema(), $"{Folder}/planning.schema.json"),
            (HiddenGameFile.Format.CreateSchema(), $"{Folder}/what-each-side-has-seen.schema.json"),
            (WorldsLook.Format.CreateSchema(), $"{Folder}/worlds.schema.json"),
            (DrivingFile.Format.CreateSchema(), $"{Folder}/driving.schema.json"),
            (RaceFile.Format.CreateSchema(), $"{Folder}/a-race.schema.json"),
            (CardsLook.Format.CreateSchema(), $"{Folder}/plain-cards.schema.json"),
            (DeckAndHandFile.Format.CreateSchema(), $"{Folder}/deck-and-hand.schema.json"),
            (CountingFile.Format.CreateSchema(), $"{Folder}/counting-cards.schema.json"),
            (BallsFile.Format.CreateSchema(), $"{Folder}/balls.schema.json"),
            (FloatingFile.Format.CreateSchema(), $"{Folder}/floating.schema.json"),
            (LampsFile.Format.CreateSchema(), $"{Folder}/lamps.schema.json"),
            (SkyFile.Format.CreateSchema(), $"{Folder}/sky-and-weather.schema.json"),
            (WaterFile.Format.CreateSchema(), $"{Folder}/water.schema.json"),
            (MaterialsFile.Format.CreateSchema(), $"{Folder}/materials.schema.json"),
            (MusicSpaceFile.Format.CreateSchema(), $"{Folder}/music-map.schema.json"),
            (PlacesFile.Format.CreateSchema(), $"{Folder}/sound-places.schema.json"),
            (VoicesSpaceFile.Format.CreateSchema(), $"{Folder}/speakers.schema.json"),
            (SettingsSpaceFile.Format.CreateSchema(), $"{Folder}/settings-room.schema.json"),
            (SavingFile.Format.CreateSchema(), $"{Folder}/saving.schema.json"),
            (ListsFile.Format.CreateSchema(), $"{Folder}/editor-lists.schema.json"),
            (CrowdFile.Format.CreateSchema(), $"{Folder}/crowd.schema.json"),
            (EffectsFile.Format.CreateSchema(), $"{Folder}/shown-effects.schema.json"));
    }
}
