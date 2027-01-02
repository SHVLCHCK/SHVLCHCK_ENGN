# Racing

## What it does

**Driving:** a blue block car on a road that goes around in a loop, up a hill and down again, with a camera behind it. It has gears, and its wheels hold well on the road, less on the sandy part and least on the grass. Walls stop it, and one key puts it back onto the road.

![A blue block car in front of a curve that goes up a hill](../../docs/man/img/driving.png)

**A race:** your blue car against three red ones, over two laps. After a countdown, a computer drives each red car with the same pedals and steering wheel that you have. They brake before corners and overtake. A map shows where everybody is, a dial shows your speed, and at the upper right are your place, the lap and the time. Signs, posts and trees stand beside the road. At the end you see the order of the race, and your best times for races and laps. When you win, the red cars get better in the next race, from easy to medium to hard.

![A blue block car and two red ones in front of a curve, with a map and a speed dial](../../docs/man/img/a-race.png)

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| **Driving:** the points of the road, its width, walls, hills and houses | [placeholder_driving.json](../data/racing/driving/placeholder_driving.json), at `road` | [DrivingFile.cs](Driving/DrivingFile.cs) | [Shvlchck.Roads](../../../../src/Shvlchck.Roads) |
| **Driving:** how well wheels hold on each ground, and its color | The same, at `surfaces` | The same | [Shvlchck.Physics](../../../../src/Shvlchck.Physics) |
| **Driving:** the camera | The same, at `camera` | [DrivingSpace.cs](Driving/DrivingSpace.cs) | [Shvlchck.ChaseCameras](../../../../src/Shvlchck.ChaseCameras) |
| **Driving:** the car, its weight, motor, springs and steering | [placeholder_car.json](../data/racing/driving/placeholder_car.json) | The same | [Shvlchck.Cars](../../../../src/Shvlchck.Cars) |
| **A race:** the laps, the countdown, the levels and the red drivers | [placeholder_race.json](../data/racing/a-race/placeholder_race.json) | [RaceSpace.cs](ARace/RaceSpace.cs) | [Shvlchck.Races](../../../../src/Shvlchck.Races) |
| **A race:** the road, the start line and the checkpoints | [placeholder_track.json](../data/racing/a-race/placeholder_track.json), at `road` and `track` | [RaceFile.cs](ARace/RaceFile.cs) | [Shvlchck.Roads](../../../../src/Shvlchck.Roads), and the clock in [Shvlchck.Courses](../../../../src/Shvlchck.Courses) |
| **A race:** signs, posts, trees and bushes | The same, at `roadside` and `thingColors` | [RaceSpace.cs](ARace/RaceSpace.cs) | [Shvlchck.Roadsides](../../../../src/Shvlchck.Roadsides) |
| **A race:** the map, the dial and the words | The same, at `map`, `dial` and `signs` | The same | [Shvlchck.RaceViews](../../../../src/Shvlchck.RaceViews) |
| **A race:** the lists of best times | [placeholder_records.json](../data/racing/a-race/placeholder_records.json), and `resultsPage` in the file above | The same | [Shvlchck.Records](../../../../src/Shvlchck.Records) |
| **A race:** how all cars drive | [placeholder_car.json](../data/racing/a-race/placeholder_car.json) | The same | [Shvlchck.Cars](../../../../src/Shvlchck.Cars) |
| What both places share: the ground and the block cars | | [RoadWorld.cs](../../../../src/Shvlchck.Placeholders/RoadWorld.cs) | |
| The sky, the haze and the sun | [placeholder_worlds.json](../data/placeholder_worlds.json) | [WorldPainter.cs](../../../../src/Shvlchck.Placeholders/WorldPainter.cs) | [Shvlchck.Graphics](../../../../src/Shvlchck.Graphics) |

**From blocks to pictures:** in the guide, [Cars and roads](../../../../docs/man/AI-Guide.md#cars-and-roads) has more about the road, the car and the race, [Metal, glass, wood and ground](../../../../docs/man/AI-Guide.md#metal-glass-wood-and-ground) makes asphalt, grass and paint, and [Sun, moon, clouds and the time of day](../../../../docs/man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day) makes a sky.

## What usually goes wrong

- **The car turns over or slides away after a change.** Change one value of the car at a time. A heavy car needs stronger springs, and a stronger motor needs wheels that hold better.
- **The space stops with a message about the road.** A curve needs room: with a large `radius`, the next point has to be far enough away. The message names the point.
- **The car shakes.** The springs are worked out several times in each step of the game. Raise `smallSteps`.
- **The camera looks through a wall.** It goes closer when something of the physics is between it and the car. So whatever you only draw and do not give to the physics can be in the way.
- **The red cars slide off the road.** Their level has more `cornering` than the wheels of the car can hold, or too much `braking`.
- **A tree is missing.** What has no room is left out: too close to the road or to something else, in a building, or in the way of the view into a corner.
- **A lap does not count.** Every checkpoint has to be passed in turn. The words on the screen say so, and the key for getting back onto the road leads to the right place.
