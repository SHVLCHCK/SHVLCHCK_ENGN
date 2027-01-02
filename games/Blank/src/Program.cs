// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Blank;
using Shvlchck.Games.Blank.Shared;

// The name of a place as the first word starts the game right there, such as play. SpaceList has all of them.
return args is [string first, .. string[] others] && SpaceList.Find(first) is SpaceEntry { Create: not null } space
    ? GameRunner.Run(others, start => new BlankGame(start, space))
    : GameRunner.Run(args, start => new BlankGame(start));
