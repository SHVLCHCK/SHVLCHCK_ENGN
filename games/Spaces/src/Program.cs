// 261231_code
// 261231_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Shared;

// The name of a space as the first word starts the game right there, such as fights/from-above. SpaceList has all of them.
return args is [string first, .. string[] others] && SpaceList.Find(first) is SpaceEntry { Create: not null } space
    ? GameRunner.Run(others, start => new SpacesGame(start, space))
    : GameRunner.Run(args, start => new SpacesGame(start));
