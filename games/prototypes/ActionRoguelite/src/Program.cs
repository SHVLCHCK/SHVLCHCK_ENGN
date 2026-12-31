// 261231_code
// 261231_documentation
using Shvlchck.Engine;
using Shvlchck.Games.ActionRoguelite;

// For trying one room, such as the hall of the Landlord, without playing down to it. The manual says how.
string? triedRoom = Environment.GetEnvironmentVariable("ACTIONROGUELITE_ROOM");

return GameRunner.Run(args, start => new ActionRogueliteGame(start, triedRoom));
