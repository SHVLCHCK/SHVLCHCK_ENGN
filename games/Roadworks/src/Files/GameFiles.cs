// 261226_code
// 261226_documentation
using Shvlchck.Core;
using Shvlchck.Games.Roadworks.Driving;

namespace Shvlchck.Games.Roadworks.Files;

/// <summary>Everything that the game reads from its data files, so that a key can read all of it again.</summary>
internal sealed record GameFiles(
    CarSettings Car, WorldFile World, AreaFile Area, CamerasFile Cameras, LookFile Look, HudFile Hud, MenusFile Menus)
{
    /// <exception cref="ShvlchckException">Thrown when a file is missing or has a mistake.</exception>
    public static GameFiles Read(GameData data)
    {
        return new GameFiles(
            CarFile.Read(data),
            data.Read(WorldFile.FileName, WorldFile.Format),
            data.Read(AreaFile.FileName, AreaFile.Format),
            CamerasFile.Read(data),
            data.Read(LookFile.FileName, LookFile.Format),
            data.Read(HudFile.FileName, HudFile.Format),
            data.Read(MenusFile.FileName, MenusFile.Format));
    }
}
