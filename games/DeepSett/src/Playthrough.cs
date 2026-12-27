using System.Numerics;
using Shvlchck.Games.DeepSett.Fighting;
using Shvlchck.Games.DeepSett.Saving;
using Shvlchck.Games.DeepSett.Walking;

namespace Shvlchck.Games.DeepSett;

/// <summary>One game from its beginning to its end, in one slot. It knows which of the remembered things mean what in this game.</summary>
internal sealed class Playthrough
{
    /// <summary>How many games a player can keep.</summary>
    public const int SlotCount = 3;

    /// <summary>The name of the number of hits that she can still take.</summary>
    public const string HitsLeft = "hitsLeft";

    /// <summary>The tiles where an enemy lived whom she has beaten.</summary>
    public const string Beaten = "beaten";

    /// <summary>The tiles where she has dug.</summary>
    public const string Dug = "dug";

    /// <summary>The tiles with something that she has opened.</summary>
    public const string Opened = "opened";

    /// <summary>A fact begins with this when it says that she has been in an area. The name of the area's file follows.</summary>
    private const string VisitedPrefix = "visited-";

    private readonly SaveSlots slots;
    private SavedGame? saved;

    /// <param name="slots">Where to save.</param>
    /// <param name="choice">The slot, and whether to go on with what is in it.</param>
    public Playthrough(SaveSlots slots, GameChoice choice)
    {
        this.slots = slots;
        Slot = choice.Slot;
        saved = choice.IsNew ? null : slots.Get(choice.Slot);
        Memory = CreateMemory();
    }

    /// <summary>Gets the slot, where 0 is the first one.</summary>
    public int Slot { get; }

    /// <summary>Gets the facts and everything else that has to be remembered. After she was beaten it is another one.</summary>
    public GameMemory Memory { get; private set; }

    /// <summary>Gets the file of the area where the game goes on, or null for a new game.</summary>
    public string? SavedArea => saved?.AreaPath;

    /// <summary>Lists the facts that the game itself sets. Conversations set all others.</summary>
    /// <param name="areaFileNames">The files of all areas.</param>
    public static IEnumerable<string> ListOwnFacts(IEnumerable<string> areaFileNames)
    {
        return areaFileNames.Select(GetVisitedFact);
    }

    /// <summary>Remembers that she was in an area, whom she has beaten there, and how many hits she has left.</summary>
    public void Remember(string areaFileName, AreaRun run)
    {
        Memory.AddFact(GetVisitedFact(areaFileName));
        Memory.SetNumber(HitsLeft, run.Hero.HitsLeft);
        Memory.SetTiles(areaFileName, Beaten, run.Enemies.ListBeatenHomes());
    }

    /// <summary>Saves the game as it is now.</summary>
    public void Save(string areaFileName, AreaRun run)
    {
        Remember(areaFileName, run);
        Vector2 feet = run.Hero.Feet;
        saved = slots.Save(Slot, Memory, new SavedPlace(run.Area.Name, areaFileName, feet.X, feet.Y, run.Hero.Walker.Facing.ToString()));
    }

    /// <summary>Forgets everything since the last save, because she was beaten.</summary>
    public void GoBackToLastSave()
    {
        Memory = CreateMemory();
    }

    /// <summary>Finds how she comes to a place of an area.</summary>
    public AreaBeginning Arrive(string areaFileName, AreaPlace place)
    {
        return new AreaBeginning(place.Feet, place.Facing)
        {
            HitsLeft = Memory.GetNumber(HitsLeft),
            BeatenHomes = Memory.GetTiles(areaFileName, Beaten),
        };
    }

    /// <summary>
    /// Finds how the saved game goes on. When another version of the game has changed the area, so that there is no room for her or not
    /// even the area anymore, she is at its start.
    /// </summary>
    /// <param name="areaFileName">The file of the area, which is the first one when the saved one is gone.</param>
    /// <param name="area">The area.</param>
    /// <param name="walk">Her box, which must have room.</param>
    /// <param name="stepsPerSecond">How many steps make one second.</param>
    public AreaBeginning Continue(string areaFileName, Area area, WalkFeel walk, int stepsPerSecond)
    {
        return Arrive(areaFileName, FindSavedPlace(areaFileName, area, walk, stepsPerSecond) ?? area.Places[AreaMark.Start]);
    }

    private AreaPlace? FindSavedPlace(string areaFileName, Area area, WalkFeel walk, int stepsPerSecond)
    {
        if (saved is null || saved.AreaPath != areaFileName)
        {
            return null;
        }

        Vector2 feet = new(saved.X, saved.Y);
        Facing facing = Enum.TryParse(saved.Direction, out Facing savedFacing) && Enum.IsDefined(savedFacing) ? savedFacing : Facing.Down;
        return new Walker(area.Map, walk, feet, stepsPerSecond).HasRoom ? new AreaPlace(feet, facing) : null;
    }

    private static string GetVisitedFact(string areaFileName)
    {
        return VisitedPrefix + Path.GetFileNameWithoutExtension(areaFileName);
    }

    private GameMemory CreateMemory()
    {
        return saved is null ? new GameMemory() : new GameMemory(saved);
    }
}
