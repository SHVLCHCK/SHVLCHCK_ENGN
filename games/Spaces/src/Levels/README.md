# Levels

## What it does

**Maps from tiles:** a map is a text, with one character for each tile. Ways, sand, water and walls find their own edges, because each tile looks at its neighbors. You can build a wall where you stand and remove it again, and the edges follow.

![A map with a way, water, sand and walls, and a white frame around the next tile](../../docs/man/img/maps-from-tiles.png)

**Rooms in 3D:** the same kind of text becomes a room with walls, pillars, a step, a hole, a few things and lamps. One key switches to the flat map, which is all that the rules know.

![A room in 3D with pillars, two lamps, a chest, a table and a hole](../../docs/man/img/rooms-in-3d.png)

**Levels that change:** rooms are put together in a new order each time. The picture above the room is the plan, with one color for each kind of room. Each door leads to the room that the plan says.

![A plan with ten rooms, and below it the first room with two doors](../../docs/man/img/levels-that-change.png)

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| **Maps from tiles:** the map, the grounds and their colors | [placeholder_tiles.json](../data/levels/maps-from-tiles/placeholder_tiles.json) | [TilesSpace.cs](MapsFromTiles/TilesSpace.cs) | [Shvlchck.TileMaps](../../../../src/Shvlchck.TileMaps) |
| **Rooms in 3D:** the map and the lamps | [placeholder_room.json](../data/levels/rooms-in-3d/placeholder_room.json) | [RoomSpace.cs](RoomsIn3d/RoomSpace.cs) | [Shvlchck.MapRooms](../../../../src/Shvlchck.MapRooms) |
| **Rooms in 3D:** the things, built from boxes | [placeholder_models.json](../data/levels/rooms-in-3d/placeholder_models.json) | The same | The same |
| **Rooms in 3D:** the look of walls and floors, the camera and the light | [placeholder_rooms.json](../data/placeholder_rooms.json) | [RoomPainter.cs](../../../../src/Shvlchck.Placeholders/RoomPainter.cs) | The same |
| **Levels that change:** the rooms, and the rules for putting them together | [placeholder_plan.json](../data/levels/levels-that-change/placeholder_plan.json) | [PlanSpace.cs](LevelsThatChange/PlanSpace.cs) | [Shvlchck.LevelPlans](../../../../src/Shvlchck.LevelPlans) |

**From blocks to pictures:** in the guide, [Ground that fits together](../../../../docs/man/AI-Guide.md#ground-that-fits-together) and [Draw a map seen from above](../../../../docs/man/AI-Guide.md#draw-a-map-seen-from-above) give a map pictures, [Pictures from the library](../../../../docs/man/AI-Guide.md#pictures-from-the-library) has houses, plants and a fence for it, [A room from a map](../../../../docs/man/AI-Guide.md#a-room-from-a-map) does it for a room, and [Rooms that are different each time](../../../../docs/man/AI-Guide.md#rooms-that-are-different-each-time) has more for plans.

## What usually goes wrong

- **A table in a room looks like a pillar.** Every solid tile becomes a wall. Leave the tile below a thing empty in the map, and make it solid after the room has been built, as `RoomSpace.cs` does.
- **The space stops with "It needs 3 rooms of the kind 'hall' with 2 exits".** The plan wants more rooms of a kind than there are. Add rooms, or ask for fewer.
- **The player cannot get to an open door.** The plan opens only some of the doors of a room, so each of them needs a free way. A test goes through all rooms and finds a door that has none.
- **The player is stuck in a wall that they have just built.** The engine leaves everybody where they are when a tile changes. So `Goal` is the next tile that the player does not touch.
