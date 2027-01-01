# Racing

## What it does

**Driving:** a blue block car on a road that goes around in a loop, up a hill and down again, with a camera behind it. It has gears, and its wheels hold well on the road, less on the sandy part and least on the grass. Walls stop it, and one key puts it back onto the road.

![A blue block car in front of a curve that goes up a hill](../../docs/man/img/driving.png)

**A race**, with laps and opponents, is not built yet.

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| **Driving:** the points of the road, its width, walls, hills and houses | [placeholder_driving.json](../data/racing/driving/placeholder_driving.json), at `road` | [DrivingFile.cs](Driving/DrivingFile.cs) | [Shvlchck.Roads](../../../../src/Shvlchck.Roads) |
| **Driving:** how well wheels hold on each ground, and its color | The same, at `surfaces` | The same | [Shvlchck.Physics](../../../../src/Shvlchck.Physics) |
| **Driving:** the camera | The same, at `camera` | [DrivingSpace.cs](Driving/DrivingSpace.cs) | [Shvlchck.ChaseCameras](../../../../src/Shvlchck.ChaseCameras) |
| **Driving:** the car, its weight, motor, springs and steering | [placeholder_car.json](../data/racing/driving/placeholder_car.json) | The same | [Shvlchck.Cars](../../../../src/Shvlchck.Cars) |
| The sky, the haze and the sun | [placeholder_worlds.json](../data/placeholder_worlds.json) | [WorldPainter.cs](../Shared/WorldPainter.cs) | [Shvlchck.Graphics](../../../../src/Shvlchck.Graphics) |

**From blocks to pictures:** in the guide, [Cars and roads](../../../../docs/man/AI-Guide.md#cars-and-roads) has more about the road and the car, [Metal, glass, wood and ground](../../../../docs/man/AI-Guide.md#metal-glass-wood-and-ground) makes asphalt, grass and paint, and [Sun, moon, clouds and the time of day](../../../../docs/man/AI-Guide.md#sun-moon-clouds-and-the-time-of-day) makes a sky.

## What usually goes wrong

- **The car turns over or slides away after a change.** Change one value of the car at a time. A heavy car needs stronger springs, and a stronger motor needs wheels that hold better.
- **The space stops with a message about the road.** A curve needs room: with a large `radius`, the next point has to be far enough away. The message names the point.
- **The car shakes.** The springs are worked out several times in each step of the game. Raise `smallSteps`.
- **The camera looks through a wall.** It goes closer when something of the physics is between it and the car. So whatever you only draw and do not give to the physics can be in the way.
