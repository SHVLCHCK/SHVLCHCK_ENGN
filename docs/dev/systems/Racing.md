❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Racing</h1>

</div>

Racing has a car with wheels, springs and gears, a camera that follows it, and roads with the land beside them, built from a line of points. On such a road it has races with computer drivers, things beside the road, and what a race shows on the screen. Its clock with laps and checkpoints is for any game.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Cars` | How a car drives, and its hardest hits | `Core`, `Physics` |
| `Shvlchck.ChaseCameras` | A camera behind something that turns. It stays in front of walls | `Core`, `Graphics`, `Physics` |
| `Shvlchck.Roads` | Roads and land from points, places on a road, and gates across it | `Core` |
| `Shvlchck.Roadsides` | Places for trees, signs and other things beside a road, from a few lines of data | `Core`, `Roads` |
| `Shvlchck.Courses` | A clock with laps and checkpoints, for cars, balls and people who run | `Core` |
| `Shvlchck.Races` | A race: countdown, laps, places, finish and computer drivers | `Cars`, `Core`, `Courses`, `Physics`, `Roads` |
| `Shvlchck.RaceViews` | The map of a track, a speed dial, and the words of a race | `Cars`, `Core`, `Courses`, `Graphics`, `Physics`, `Races`, `Roads` |

## Public names

- **Cars:** `Car`, `CarControls`, `CarSettings`, `StandingPlace`, `Wheel`, `HardestHits`, `Hit`, `HitKind`, and the parts of the settings: `ChassisSettings`, `ChassisBall`, `ChassisBar`, `ChassisPoint`, `WheelSettings`, `SpringSettings`, `TireSettings`, `CarEngineSettings`, `GearSettings`, `BrakeSettings`, `SteeringSettings`, `BalanceSettings`
- **ChaseCameras:** `ChaseCamera`, `ChaseCameraSettings`
- **Roads:** `RoadPlan`, `RoadPoint`, `RoadStretch`, `RoadStrip`, `RoadBuilding`, `GroundHill`, `RoadBuildSettings`, `RoadBuilder`, `Land`, `LandTriangle`, `StandingBuilding`, `OutlineCorner`, `RoadLine`, `RoadPlace`, `RoadPosition`, `RoadGate`
- **Roadsides:** `RoadsidePlan`, `ThingKind`, `SolidPart`, `CornerSigns`, `ThingRow`, `RowSide`, `ThingGroup`, `SingleThing`, `RoadsidePlanner`, `StandingThing`
- **Courses:** `CourseClock`, `CourseRules`, `CourseKind`, `CourseState`, `CourseEvents`
- **Races:** `Race`, `RaceState`, `Racer`, `RaceTrack`, `TrackSettings`, `TrackRun`, `RaceSettings`, and its parts: `RaceRules`, `DriverLevel`, `RaceDriver`, `DriverHabits`, `CatchUpSettings`
- **RaceViews:** `TrackMap`, `TrackMapLook`, `SpeedDial`, `SpeedDialLook`, `RaceSigns`, `RaceSignsLook`, `StartLine`

Errors: `SHV12001` for a car whose numbers do not fit together, `SHV13001` for a road that cannot be built, `SHV37001` for a race whose rules or drivers do not fit together, `SHV38001` for things beside a road that cannot be placed.

## Decisions that hold

**Small libraries and not one.** A camera behind a boat needs no car, and a road can be for people who walk. Cars, camera and roads do not know each other, and the clock knows nothing of any of them. The camera is not in `Graphics`, because it looks for walls with the physics.

**The car**

- **A wheel is a look down from the car,** not a thing of its own. Its spring is described by swings in a second and by how quickly they calm down, so the weight does not change how the car sits.
- **A tire has one limit for steering, braking and driving together.** It grows with how hard the spring presses it down. The grip falls to 85 % in a slide.
- **The front holds a little better than the rear,** 1.12 to 1. So the rear slides first, and steering back catches it.
- **The car cannot roll over,** and turns level in the air. Gears are chosen by speed only.
- **`CarControls` is all that a driver needs:** throttle, brake and steering. A computer driver uses the same.
- **The game runs the physics four times in each step,** so that stiff springs stay calm.

**Roads**

- **A point is a corner between two straights, rounded with a part of a circle.** So a corner has the radius that the file says. A curve through all points would swing where nobody expects it.
- **Heights and widths change smoothly and never go past their points.**
- **Road and land are one net of triangles without a hole.** All places are whole steps of 1/1024 meter, so no rounding can open one. After building, each side of a triangle must have a neighbor.
- **`RoadBuilder.FindMistakes` lists all mistakes at once,** with the names of the points.
- **How a road, a wall or a building looks stays in the game.**

**The clock**

- **It knows checkpoints only by their numbers.** The game finds out who touched which one. So one clock replaces the three of Roadworks, Marble Run and Spadework.
- **Times are exact within a step.** `Pass` takes the share of the step at which a checkpoint was touched.

**Races**

- **The race moves the cars and the world itself.** A game calls one method in each step, and cannot forget the small steps or their order.
- **Drivers use only `CarControls`.** They have the same car as the player and no help from outside, except for `catchUp`, which a file has to ask for.
- **Drivers know their speed before they drive.** When a race is made, each place of the track gets the highest speed from which the car can still brake for everything ahead, with the friction of the surface.
- **A level says how good all drivers are,** and a driver differs only a little from it. So one number makes a race harder, and not three.
- **All decide before the first one moves,** so the order in the file is no advantage.
- **Places follow the way on the road without anything left out.** A shortcut brings nobody ahead.
- **Every race ends.** Some time after the winner it is over, also for somebody who stands still.

**Things beside the road**

- **A plan gives kinds with a size, and never a look.** One game draws boxes, and another one trees.
- **What has no room is left out** in rows and groups. A single thing without room is a mistake, because somebody wanted it there.
- **Nothing hides a corner.** The planner looks along the road as a driver does, and moves or leaves out what is in the way.

**The map, the dial and the words** are drawn in the exact size of the window, so they are sharp at every size. When it changes, they are made again.

## What is still weak

- Nobody has raced by hand yet. So it is not known whether the levels are too easy or too hard.
- A driver who creeps up behind a car that stands still can get stuck there, and is put back on the road after a few seconds.
- All cars of a race drive with the same file, and there is one player.
- Drivers do not defend their place, and make no mistakes on purpose.
- An engine cannot be heard. Roadworks, which is in the archive, has a sound of its own in `src/Playback`.
- A car has four wheels, no handbrake and no damage, and drives only on surfaces that never move.
- A road goes around once. It has no crossings, bridges, forks or loose ends, and does not lean in corners.
- The camera does not see other cars.

## Real streets, for a later game

csb left them out on 2026-12-26. This was checked that day. It is Claude's reading and not legal advice.

- **OpenStreetMap has good lines for streets.** Widths and building heights are often missing. Hills need another source, such as USGS 3DEP or Copernicus GLO-30.
- **It is downloaded once while making the game,** with the Export button on openstreetmap.org or the Overpass service. The game itself never uses the network.
- **It may be used in a game that is sold,** with the credit "© OpenStreetMap contributors" and a link to the license. Track data made from the map stays under that license, the ODbL, and anyone who gets the game must be able to get that data free. The game's code is not affected.
- **Pages:** [copyright](https://www.openstreetmap.org/copyright), [ODbL](https://opendatacommons.org/licenses/odbl/1-0/) sections 4.2 to 4.7, [attribution](https://osmfoundation.org/wiki/Licence/Attribution_Guidelines), [downloading](https://wiki.openstreetmap.org/wiki/Downloading_data), [editing API policy](https://operations.osmfoundation.org/policies/api), [Copernicus license](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/DEM/resources/license/License-COPDEM-30.pdf), [USGS 3DEP](https://www.usgs.gov/3d-elevation-program/about-3dep-products-services)

## Read next

- [The space Racing](../../../games/Spaces/src/Racing/README.md) in Common Ground, to see a block car on a road, and a race against three others
- [Cars and roads](../../man/AI-Guide.md#cars-and-roads) in the guide
- [The rules for changing cars, cameras and roads](../../../.github/agents/SHVLCHCK-Driving.agent.md)

**History:** step 133 in [its making-of file](../makingof/R27.01.00.08.md), and steps 47 to 53, in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
