// 261230_code
// 261230_documentation
using System.Numerics;
using Shvlchck.Conversations;
using Shvlchck.TileMaps;

namespace Shvlchck.StoryMaps;

/// <summary>Somebody to talk to, who stands at a mark of a map.</summary>
/// <param name="Name">The name, which is also the mark.</param>
/// <param name="Tile">The tile on which the person stands.</param>
/// <param name="Conversation">What the person says.</param>
public sealed record StoryPerson(string Name, TileMark Tile, ConversationFile Conversation)
{
    /// <summary>Gives who is near enough to talk to, or null.</summary>
    /// <param name="people">Everybody.</param>
    /// <param name="feet">Where the hero stands, in tiles.</param>
    /// <param name="withinTiles">How far away the edge of the tile may be.</param>
    public static StoryPerson? FindNear(IEnumerable<StoryPerson> people, Vector2 feet, float withinTiles)
    {
        ArgumentNullException.ThrowIfNull(people);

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
