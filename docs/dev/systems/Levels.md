❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Levels</h1>

</div>

Levels are maps drawn with letters in a JSON file. One set of libraries reads the map and moves boxes through it, another one draws it from above, from the side or as rooms in 3D. More libraries put together a level that is different each time, and add traps.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.TileMaps` | The map, its shapes and marks, and boxes that move through it | `Core` |
| `Shvlchck.MapViews` | Draws a map from above and from the side, with fences, things and people | `Animation`, `Core`, `Graphics`, `TileMaps` |
| `Shvlchck.StoryMaps` | People on a map who talk, and the check of conversations, quests and finds together | `Conversations`, `Core`, `Finds`, `Quests`, `TileMaps` |
| `Shvlchck.LevelPlans` | Puts rooms together into a level that is different each time | `Core` |
| `Shvlchck.MapRooms` | Floors, walls and things in 3D from a map | `Core`, `Graphics`, `TileMaps` |
| `Shvlchck.Traps` | Holes, soft walls, walls that push, and bells | `Core`, `Enemies`, `Fights`, `TileMaps` |
| `Shvlchck.TrapViews` | Draws these traps in 3D | `Core`, `Effects`, `Graphics`, `MapRooms`, `TileMaps`, `Traps` |

## Public names

- **TileMaps:** `TileMap`, `TileMapEntry`, `TileEntry`, `TileShape`, `TileShapeExtensions`, `TileMark`, `MarkedTiles`, `TileBox`, `BoxSize`, `MovingLedge`, `TileRange`, `GroundLayout`, `IGroundTiles`, `TileQuarter`, `QuarterCase`
- **MapViews, from above:** `MapGround`, `MapGroundFile`, `MapFence`, `MapThing`, `MapPiece`, `MapPeople`, `MapPerson`, `MapFigurePicture`, `MapFigureLook`, `MapFigureMotion`, `MapFigureAnimations`, `WalkingPicture`, `MapLayers`, `MapOrder`, `Standing`, `StandingKind`, `PatternPlace`, `TilesInView`
- **MapViews, from the side:** `SideGround`, `SideGroundFile`, `SidePart`, `SideMapPiece`, `SideShape`, `SideFigureMotion`, `SideFigureLook`, `SideFigurePicture`, `SidePose`, `FarPicture`
- **StoryMaps:** `StoryCheck`, `StoryPerson`
- **LevelPlans:** `LevelPlanRules`, `LevelPlanMaker`, `LevelPlan`, `LevelPlanCheck`, `LevelPlanRulesCheck`, and the parts of a plan, which begin with `LevelPlan` too
- **MapRooms:** `RoomShapes`, `RoomLook`, `RoomMeshes`, `RoomPictures`, `RoomSurfaceBuilder`, `WallThings`, `PlacedWallThing`, `ModelsFile`, `ModelShelf`, `ModelBuilder`, `PictureShelf`, and the parts of a room, which begin with `Room`
- **Traps and TrapViews:** `DugHoles`, `SoftWalls`, `PushingWalls`, `StruckBell`, their settings, and for each a class that ends in `Picture` and one that ends in `Look`

Errors: `SHV8001` for a map, with its line and column.

## Decisions that hold

**Moving through tiles**

- **Places are whole numbers, 512 for each tile.** The box moves one of them at a time and looks before each, first to the side and then up or down. So it passes through nothing at any speed, stops exactly at a wall, and slides along walls by itself.
- **The middle of a box walks on slopes, and its whole width on flat ground.** A box wider than a tile rests on the highest ground below it, like a crate.
- **A tile beside the box is a wall, unless a slope leads onto it.** The heights of the two tiles at their shared side decide, so no pair of tiles needs a rule of its own.
- **A ledge holds only a box whose lower side is exactly at its top.**
- **Beside a map is a wall, and above and below it is nothing.** Seen from above, `IsSolidAboveAndBelow` closes it.
- **Any tile can change with `SetShape`.** Whoever stands in new ground stays there, and `IsFree` says so.

**Files and pictures**

- **A level is one file with a `legend` and `rows`.** A character can have a `mark`, which is a name that only the game understands.
- **Tiles are put together from quarters** by `GroundLayout`, which looks at the neighbors. So a map never names an edge. A fence is one mark too, and the right one of its 16 pictures is found.
- **What stands on a tile hides its ground,** which then comes from its neighbors.
- **A map takes pictures of [the library](../../man/Pictures.md) by the name of their file.** `groundPieces` and `pieces` stand beside the numbers that a game writes itself, and both end in the same parts (`MapGroundParts`, `SideGroundParts`). So there is one way to draw a map. The roles of a fence are the names of its 16 cases.
- **`MapGround.SetMark` changes one tile while a game runs,** such as for a fence that somebody builds, and its neighbors get the right pieces. It changes only the picture: `TileMap.Marks` stay as they were read, and `SetShape` makes the tile solid.
- **What lies flat is one layer above the ground.** An open gate reaches over the next tile, whose ground is drawn later.
- **Something wider than a tile** has its mark on the lower left one.

**Levels that change**

- **`LevelPlanCheck` does not trust `LevelPlanMaker`.** It looks at the finished level anew. `LevelPlanRulesCheck` finds rules that cannot work before a level is made.
- **Each place has random numbers of its own,** and rooms are sorted by name. A new room at one place does not change the others.

**Rooms in 3D**

- **Front walls are found, not written into the map:** the solid tiles at the lower end of a column, with something open behind them.
- **A map is drawn sharp or smooth as a whole.** `isSmooth` in its file is for cartoons, which have smaller copies for small windows. Left out, every pixel stays sharp. `gap` keeps the patterns of a smooth ground apart, because smooth drawing mixes what is side by side.
- **Traps do not need graphics,** so their rules can be tested without a picture. That is why `TrapViews` is a library of its own.
- **A wall that pushes closes a column only when it is fully covered.** It waits when somebody has no room, and never hurts.

## What is still weak

- A map has one layer. Slopes exist only in the view from the side, and there are no walls between two tiles and no ceilings with a slope.
- Two trees of a kind look the same, because one mark has one picture.
- Slanted ways and ponds have steps, because they follow the tiles.
- The water of the library has several pictures, and only the first is shown. A way stops at a gate, because the gate hides its ground.
- Ground seen from the side has pieces for its lower edges that `SideGround` does not draw.
- Rooms in 3D have no stairs. A round hole needs a rectangle of tiles.
- `StoryCheck` looks at one map, not at several connected ones.
- `StoryMaps` has 95 lines. It stays a library, because in any other one that library would suddenly need talks, quests and finds together.

## Read next

- [The space Levels](../../../games/Spaces/src/Levels/README.md) in Common Ground, to see a map whose tiles change, a room in 3D from a map, and rooms in a new order each time
- [2D levels](../../man/AI-Guide.md#2d-levels), [Draw a map seen from above](../../man/AI-Guide.md#draw-a-map-seen-from-above) and [Rooms in 3D](../../man/AI-Guide.md#rooms-in-3d) in the guide
- [The rules for tile maps](../../../.github/agents/SHVLCHCK-TileMaps.agent.md), [for the view from above](../../../.github/agents/SHVLCHCK-SeenFromAbove.agent.md) and [for rooms, plans and traps](../../../.github/agents/SHVLCHCK-RoomsAndThings.agent.md)

**History:** steps 25, 33, 35, 38, 60, 112b, 115, 117, 118, 125 (K), in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
