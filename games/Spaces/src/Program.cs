// 270101_code
// 270101_documentation
using Shvlchck.Engine;
using Shvlchck.Games.Spaces;
using Shvlchck.Games.Spaces.Map;
using Shvlchck.Games.Spaces.Shared;

// The name of a space as the first word starts the game right there, such as fights/from-above. SpaceList has all of them.
// The last results of the tests make places on the map red. Only somebody who works on the game has them.
return args is [string first, .. string[] others] && SpaceList.Find(first) is SpaceEntry { Create: not null } space
    ? GameRunner.Run(others, start => new SpacesGame(start, space, FailingTests.FindSpaces(start.Data.Folder)))
    : GameRunner.Run(args, start => new SpacesGame(start, failing: FailingTests.FindSpaces(start.Data.Folder)));
