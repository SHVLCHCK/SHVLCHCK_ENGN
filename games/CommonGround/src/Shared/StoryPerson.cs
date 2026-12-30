// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Conversations;
using Shvlchck.TileMaps;

namespace Shvlchck.Games.CommonGround.Shared;

/// <summary>Somebody to talk to, who stands at a mark of a map.</summary>
internal sealed record StoryPerson(string Name, TileMark Tile, ConversationFile Conversation)
{
    /// <summary>Gives who is near enough to talk to, or null.</summary>
    public static StoryPerson? FindNear(IEnumerable<StoryPerson> people, Vector2 feet, float withinTiles)
    {
        foreach (StoryPerson person in people)
        {
            Vector2 corner = new(person.Tile.Column, person.Tile.Row);

            if (Vector2.DistanceSquared(feet, Vector2.Clamp(feet, corner, corner + Vector2.One)) <= withinTiles * withinTiles)
            {
                return person;
            }
        }

        return null;
    }
}
