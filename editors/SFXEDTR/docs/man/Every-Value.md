# Every value

This page is for looking something up. [Parts](Parts.md) explains how to work with values.

- The column "What it can be" has the smallest and the largest number that the editor takes. "By chance" means that the value can also be two numbers, and chance takes one between them. "Over time" means that it can have a [curve](Timeline-and-Curves.md#curves).
- The column "In the file" has the name that stands in the file of the effect. You need it only when you change a file by hand, or talk about it with an AI agent.

A program writes this page from what the engine itself knows, so the numbers are always the right ones.

## What every part has

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Wait | When it starts, in seconds from the beginning of the effect, or from the moment that "Start with" or "Start after" names. Without it, it starts then at once. | 0 to 600, by chance | `start` |
| Start with | The id of another part. "Wait" then counts from the beginning of that part. | Another part | `startWith` |
| Start after | The id of another part. "Wait" then counts from the end of that part, when nothing of it is left. A part without an end ends when the game ends the effect. | Another part | `startAfter` |
| Right | How far to the right of the place of the effect it is. Below 0 it is to the left. | -1000 to 1000 | `right` |
| Up | How far above the place of the effect it is. Below 0 it is below. | -1000 to 1000 | `up` |
| Where a beam ends | Whether it is where the beam of the effect ends, and not at the place of the effect. | On or off | `atEnd` |
| When it is hit | Whether it begins each time the game says that something hit the effect, such as a shield, and at that place. It does not begin by itself then. | On or off | `onHit` |
| Is off | Whether it is switched off. Then nothing of it is seen, heard or felt, and nothing bursts out of it. Parts that wait for it still begin at the same moment. | On or off | `isOff` |

## What everything that flies has

These are the values of sparks, smoke and pieces. Each of the three has some more, which come after this table.

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Color | The name of the color. For puffs, it is that of the smoke. | A color of the effect | `color` |
| Other color | The name of a second color, which about half of them have. | A color of the effect | `otherColor` |
| End color | The name of the color to which they change until they are gone. | A color of the effect | `endColor` |
| How many | How many there are. They begin all at once, or one after the other when there is "Goes on for". A part has either this or "Per second". | 0 to 1000, by chance | `count` |
| Per second | How many begin in each second. A curve goes on for "Goes on for". | 0 to 2000, by chance or over time | `perSecond` |
| Goes on for | For how long new ones begin, in seconds. Without it, "Per second" goes on until the game ends the effect. | 0.01 to 600 | `seconds` |
| Time of each | How long each one is there, in seconds. | 0.05 to 60, by chance | `life` |
| Size | How wide and high each one is. | 0 to 1000, by chance or over time | `size` |
| Opacity | How solid each one is. 0 cannot be seen, and 1 is solid, which also counts without this value. | 0 to 1, by chance or over time | `opacity` |
| Spread | How far from the place they begin, to every side along the ground. | 0 to 1000, by chance | `spread` |
| Empty middle | How much of the middle of "Spread" stays empty. 1 puts all of them at its edge, such as for a ring. Without it, they begin everywhere, and most of them near the middle. | 0 to 1 | `hollow` |
| Spread up | How far above the place they begin. A range such as \[-2, 2] fills the air around it. | -1000 to 1000, by chance | `spreadUp` |
| Sideways | How fast they fly apart, to every side along the ground, in units each second. | 0 to 1000, by chance | `sidewaysSpeed` |
| Upward | How fast they fly up at first, in units each second. Below 0 they fly down. | -1000 to 1000, by chance | `upwardSpeed` |
| Fly apart | How fast they fly apart in every direction, also up and down, like the stars of a firework, in units each second. | 0 to 1000, by chance | `outwardSpeed` |
| Forward | How fast they fly in the direction that the game gives the effect, in units each second. | -1000 to 1000, by chance | `forwardSpeed` |
| Gravity | How strongly they are pulled down: how much faster they fall each second. | 0 to 1000, by chance | `gravity` |
| Rising | How fast they rise all the time, such as warm smoke, in units each second. Below 0 they sink. | -1000 to 1000, by chance | `rising` |
| Wind | How fast a wind of their own takes them to the right all the time, in units each second. Below 0 it is to the left. | -1000 to 1000, by chance | `wind` |
| Follows wind | How much of the wind that the game gives takes them along. 1 is as fast as the wind. | 0 to 2, by chance | `followsWind` |
| Slow down | Which part of their speed they lose each second, such as 2 for smoke. | 0 to 100, by chance | `slowing` |
| Winding way | How far their way along the ground bends each second, in degrees, such as \[-90, 90] for fireflies. | -3600 to 3600, by chance | `bendDegrees` |
| Circling | How far they circle around the place each second, in degrees. In 3D and seen from above, they circle along the ground. | -3600 to 3600, by chance | `circleDegrees` |
| Circle gets wider | How fast the circle gets wider in which they fly around the place, in units each second, such as for a whirlwind that opens toward the top. Below 0 it gets narrower. It needs "Circling". | -1000 to 1000, by chance | `circleWidening` |
| Pull | How strongly they are pulled to the place: how much faster they fly there each second. Below 0 they are pushed away. | -1000 to 1000, by chance | `pull` |
| Turning | How far they turn each second, in degrees, such as \[-180, 180]. Without it they stand straight. | -3600 to 3600, by chance | `turnDegrees` |
| Ground below | How far below the place of the effect the ground is. They land there and stay, or jump up again with "Bounce". Without it they fall on. | 0 to 1000 | `groundBelow` |
| Bounce | How much of their speed they keep when they hit the ground, so that they jump up again. It needs "Ground below". | 0 to 1, by chance | `bounce` |
| Burst into | The ids of the parts that begin where one of these is when it bursts, such as the sparks of a rocket. Those parts do not begin by themselves. Each can wait a moment with "Wait". | Other parts | `burstInto` |
| Bursts after | After how many seconds each of them bursts. Without it, they burst when their time is over. | 0 to 60, by chance | `burstAfter` |
| Flies to end | After which part of its life each one leaves its own way and flies to where the effect ends, which the game gives, such as a coin to its counter. It gets there just before its time is over. 0 sets out at once, and 0.4 after two fifths. | 0 to 0.9 | `fliesToEnd` |
| Moves along | Whether they move along when the game moves the effect. Without it, they stay behind where they began. | On or off | `movesAlong` |
| Shine | How much of their brightness they keep in the dark. 1 is as bright as by day, and without it they are as dark as the world. More than 1 is brighter than white, which only a game with bright light can show. | 0 to 100 | `shine` |
| Halo | How strong the soft light around each one is, in a game with effects of light. | 0 to 1 | `halo` |
| Takes light | Whether the sun, its shadows and the lamps of a 3D world fall on them, such as for smoke and dust. Without it, puffs and pieces take that light, and particles always have their own colors there. | On or off | `isLit` |

## Sparks and specks

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Picture | What each one looks like. The art style decides about its edges. | Glow, Disk, Square, Star, Leaf, Heart | `picture` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Smoke and fire

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Fire | How much of each one is fire. 1 glows everywhere, 0.4 only between dark lumps, and 0 is smoke, which also counts without this value. The curve "Burn" lets it cool down. | 0 to 1, by chance or over time | `heat` |
| Fire color | The name of the color of the fire where it is not hottest. It needs "Fire". | A color of the effect | `glowColor` |
| Bright color | The name of the color of the fire where it is hottest. Without it, that is the same as "Fire color". | A color of the effect | `hotColor` |
| Worn off | How much of each one is worn off. It gets holes and becomes smaller until nothing is left at 1. Without it, that happens in the second half of its time. | 0 to 1, by chance or over time | `wear` |
| Ragged edge | How ragged their edges are, from 0 for a round ball to 1. Without it, this is 0.5. | 0 to 1 | `ragged` |
| Height | How high each one is for its width, such as 1.7 for flames. 1 is as high as wide, which also counts without this value. | 0.1 to 10 | `heightForWidth` |
| Softness | How softly they fade in 3D where they meet something solid, in units of the world. Without it, this is half of their size. 0 cuts them off. Only the realistic style fades. | 0 to 100 | `softness` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Solid pieces

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Form | What each one is: a "Stone" with corners, a thin "Shard" as of glass, a long "Plank", a "Ball", a pointed "Crystal", or the "Own" pieces of the figure or thing that the effect breaks. | Stone, Shard, Plank, Ball, Crystal, Own | `form` |
| Breaks like | Of what the thing is made that falls into its "Own" pieces: "Glass" has long splinters around the place of the hit, "Clay" a few thick pieces, "Metal" long plates, and "Earth" many small crumbs. Without it, this is "Clay". | Glass, Clay, Metal, Earth | `material` |
| Grows from the ground | Whether each crystal grows out of the ground where it begins, and leans away from the middle. A curve of "Size" says how it grows. It stays there, so give it no speed. | On or off | `fromGround` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Bands and tails

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Behind | The id of a part with things that fly, which each get a band of their own. Without it, the band is behind the place of the effect, when the game moves it. | Another part | `behind` |
| Color | The name of the color at the front. | A color of the effect | `color` |
| End color | The name of the color at the back. Without it, that is the same as at the front. | A color of the effect | `endColor` |
| Bright color | The name of the color of a bright line in the middle. | A color of the effect | `hotColor` |
| Width | How wide it is. A curve goes on from the front to the back, such as "Fade" for a point at the back. | 0 to 1000, by chance or over time | `width` |
| Behind a swing | Whether it lies between the handle and the tip of a weapon, which the game gives in each step. A swing then leaves a crescent. "Width" says how much of the weapon it covers, from its tip on, and 1 is all of it. | On or off | `isSwing` |
| Opacity | How solid it is. A curve goes on from the front to the back. Without it, it fades toward the back. | 0 to 1, by chance or over time | `opacity` |
| Time of each | For how long each piece of it stays, in seconds. Together with the speed, this is how long the band gets. | 0.02 to 10 | `life` |
| Shine | How bright it is by itself. 1 is as bright as by day, and without it, it is as dark as the world. More than 1 is brighter than white, which only a game with bright light can show. | 0 to 100 | `shine` |
| Halo | How strong the soft light around it is, in a game with effects of light. | 0 to 1 | `halo` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Flash, ring and pattern

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Form | The pattern: a soft "Glow", a "Ring" that is sharp outside, or a "Star". A "Circle", a "Slice" and a "Strip" warn of a hit and fill up until it comes. "Dark lines" run toward the middle from all sides, as in a comic. "Painted" is one or two of the painted patterns, such as a honeycomb or runes, also on a ball or a wall. | Glow, Ring, Star, Circle, Slice, Strip, Lines, Painted | `form` |
| Color | The name of the color. | A color of the effect | `color` |
| Bright color | The name of the color where it is brightest. Without it, it has one color. | A color of the effect | `hotColor` |
| Size | How wide it is. A curve goes on for "Goes on for", such as "Swell" for a ring that runs outward. | 0 to 1000, by chance or over time | `size` |
| Opacity | How solid it is. A curve goes on for "Goes on for". | 0 to 1, by chance or over time | `opacity` |
| Goes on for | For how long it is there, in seconds. Without it, it is there until the game ends the effect. | 0.02 to 600 | `seconds` |
| Lies flat | Whether it lies on the ground. Without it, it faces the viewer. | On or off | `liesOnGround` |
| Height | How high it is for its width. Without it, this is 1, or in 2D 0.4 when it lies on the ground. | 0.05 to 20 | `heightForWidth` |
| Worn off | How much of it is worn off. A ring breaks into pieces, and a star gets smaller. A curve goes on for "Goes on for". | 0 to 1, by chance or over time | `wear` |
| Ring width | How wide the ring is, as a part of the way from its middle to its edge. Without it, this is 0.25. For a painted pattern, it counts when "Seen where" is "Ring". | 0.01 to 1 | `ringWidth` |
| Rays | How many rays the star has. Without it, there are 4. For "Dark lines", it is their number, which is 60 without it. | 2 to 200, whole | `rays` |
| Filled | How full a circle, a slice or a strip is. A curve goes on for "Goes on for". Without it, it fills until its end, when the hit should come. | 0 to 1, by chance or over time | `full` |
| Open | How wide a slice is open, in degrees. Without it, this is 90. It points in the direction that the game gives the effect, as a strip does. | 5 to 360 | `openDegrees` |
| Turned at first | How far it is turned at first, in degrees, such as \[0, 360] for any way. | -360 to 360, by chance | `turnedDegrees` |
| Turning | How far it turns each second, in degrees. | -3600 to 3600, by chance | `turnDegrees` |
| Pattern | Which painted pattern it is. Without it, these are "Clouds". | Clouds, Flames, Waves, Swirl, Sparks, Frost, Cracks, Crystals, Honeycomb, Scales, Net, Bubbles, Stars, Crosses, Arrows, Runes, Rune ring, Seal, Rings, Rays, Spiral, Strands, Pulses, Drips, Gleam, Falls | `pattern` |
| Second pattern | A second painted pattern. "Mixed" says how the two come together. | Clouds, Flames, Waves, Swirl, Sparks, Frost, Cracks, Crystals, Honeycomb, Scales, Net, Bubbles, Stars, Crosses, Arrows, Runes, Rune ring, Seal, Rings, Rays, Spiral, Strands, Pulses, Drips, Gleam, Falls | `secondPattern` |
| Mixed | How the two patterns come together: only where "Both" are, wherever "Either" is, the first "Without" the second, or the second one "Bends" the first. Without it, this is "Both". | Both, Either, Without, Bends | `mix` |
| Seen where | Where the pattern is seen: in a round "Disk", on the "Whole" square, in a "Ring", mostly at the "Edge", solid below where it "Fades up", in the shape of a "Crystal", or in a torn "Time between". Without it, it is a "Disk". | Disk, Whole, Ring, Edge, Fades up, Crystal, Gap | `mask` |
| How fine | How often the pattern comes between the middle and the edge. For rays, spirals, seals and rings of runes, it is their number. Without it, this is 3. | 0.1 to 100 | `repeat` |
| How fine, second | The same for the second pattern. Without it, this is 3. | 0.1 to 100 | `secondRepeat` |
| Flow right | How fast the pattern moves to the right inside of its shape, in halves of its size each second. | -20 to 20 | `flowRight` |
| Flow up | How fast the pattern moves up inside of its shape, in halves of its size each second. | -20 to 20 | `flowUp` |
| Stretch | How much the pattern gets larger and smaller again and again. | 0 to 1 | `stretch` |
| Swinging | How much the pattern swings like something under water. | 0 to 1 | `wobble` |
| Between the lines | How much of the color is also between the lines of the pattern. | 0 to 1 | `fill` |
| How much is there | How much of the pattern is there. A curve goes on for "Goes on for", such as "Grow" or "Hold". While it grows or goes, its border shines. | 0 to 1, by chance or over time | `grown` |
| Grows for | How long it takes until the pattern is all there, in seconds. When the effect ends, it goes the same way back. Without it, it is there at once. | 0.01 to 60 | `growSeconds` |
| Grows how | How the pattern grows: in uneven "Spots", "Outward", "Upward", in whole "Pieces" or "Around" the middle. Without it, it grows in "Spots". | Spots, Outward, Upward, Pieces, Around | `grows` |
| On a ball | Whether the pattern covers a ball, such as a shield. When something hits it, a ripple spreads from there. | On or off | `onBall` |
| On a wall | Whether the pattern stands like a wall, which looks in the direction of the effect. | On or off | `onWall` |
| Glow at the ground | How far from the ground its edge glows where it meets it. In 2D, "Ground below" says where the ground is. | 0 to 100 | `groundGlow` |
| Ground below | How far below its place the ground is in 2D, which cuts it off there. In 3D, the ground of the world does that. | 0 to 1000 | `groundBelow` |
| Shine | How bright it is. 1 is as bright as by day, which also counts without this value. More than 1 is brighter than white, which only a game with bright light can show. | 0 to 100 | `shine` |
| Halo | How strong the soft light around it is, in a game with effects of light. | 0 to 1 | `halo` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Beams and lightning

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Form | What way it takes: "Straight", "Bent" to one side, or ragged as "Strikes a minute". | Straight, Bent, Lightning | `form` |
| Color | The name of the color of its soft edge. | A color of the effect | `color` |
| Bright color | The name of the color of its bright middle. Without it, it has one color. | A color of the effect | `hotColor` |
| Width | How wide it is with its soft edge. A curve goes on for "Goes on for". | 0 to 100, by chance or over time | `width` |
| Bright middle | How wide its bright middle is, as a part of the width. Without it, this is 0.35. | 0 to 1 | `core` |
| Opacity | How solid it is. A curve goes on for "Goes on for". | 0 to 1, by chance or over time | `opacity` |
| Goes on for | For how long it is there, in seconds. Without it, it is there until the game ends the effect. | 0.02 to 600 | `seconds` |
| Grows for | How long it takes until it reaches its other end, in seconds. Without it, it is there at once. | 0.01 to 60 | `growSeconds` |
| Reach | How long it is when the game does not say where it ends. It then goes in the direction of the effect. Without it, this is 6. | 0.1 to 1000 | `reach` |
| Pattern | The pattern that runs along a straight or bent one, such as "Pulses", "Strands", "Waves" or "Crosses". Without it, it is even. | Clouds, Flames, Waves, Swirl, Sparks, Frost, Cracks, Crystals, Honeycomb, Scales, Net, Bubbles, Stars, Crosses, Arrows, Runes, Rune ring, Seal, Rings, Rays, Spiral, Strands, Pulses, Drips, Gleam, Falls | `pattern` |
| How fine | How often the pattern comes in one unit of the world. Without it, this is 1. | 0.05 to 50 | `repeat` |
| Flow | How fast the pattern runs to the other end, in units each second. Below 0 it runs back, as if the beam sucked something in. | -100 to 100 | `flow` |
| Bend | How far up the middle of a bent one is, as a part of its length. Below 0 it hangs down. Without it, this is 0.2. | -2 to 2 | `bend` |
| Swinging | How much a straight or bent one swings like a rope. | 0 to 1 | `wobble` |
| Width at its start | How wide it is at its start, as a part of its width. Without it, this is 1, and 0 is a point. | 0 to 10 | `startWidth` |
| Width at its end | How wide it is at its end, as a part of its width. Without it, this is 1, and 0 is a point. | 0 to 10 | `endWidth` |
| Glow at its start | How large the round light at its start is. | 0 to 100 | `startGlow` |
| Glow at its end | How large the round light at its end is, and at each place where lightning jumps on. | 0 to 100 | `endGlow` |
| Jagged | How ragged lightning is. Without it, this is 0.5. | 0 to 2 | `jagged` |
| Forks | How many forks lightning has. | 0 to 12, whole | `forks` |
| New ways a second | How often lightning takes another way in one second. Without it, it stays as it is. | 0.1 to 5 | `waysPerSecond` |
| Jumps after | How many seconds it takes until it jumps on from each place to the next, when the game gives several. | 0 to 10 | `jumpSeconds` |
| Flicker | How much of its light can go away while it flickers. Without it, it is steady. | 0 to 1 | `flicker` |
| Flicker speed | How often its brightness changes in one second while it flickers. Without it, this is 3. More than 5 can make people ill. | 0.1 to 5 | `changesPerSecond` |
| Shine | How bright it is. 1 is as bright as by day, which also counts without this value. More than 1 is brighter than white, which only a game with bright light can show. | 0 to 100 | `shine` |
| Halo | How strong the soft light around it is, in a game with effects of light. | 0 to 1 | `halo` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Light on the surroundings

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Color | The name of the color. | A color of the effect | `color` |
| Strength | How much light there is in the middle. 1 is full light. In 3D, light gets weaker faster on its way, so a lamp there needs about 4. A curve goes on for "Goes on for". | 0 to 10, by chance or over time | `strength` |
| Reach | How far the light reaches to each side. A curve goes on for "Goes on for". | 0.01 to 1000, by chance or over time | `reach` |
| Goes on for | For how long it shines, in seconds. Without it, it shines until the game ends the effect. | 0.01 to 600 | `seconds` |
| Height | How high the light is for its width. 1 is a circle, which also counts without this value, and 0.7 looks right on ground that is seen at a slant. It makes no difference in 3D. | 0.1 to 10 | `heightForWidth` |
| Spot | How wide the bright spot is that shows the lamp itself. Without it, only its light is seen. | 0 to 1000 | `spot` |
| Halo | How strong the soft light around that spot is. | 0 to 1 | `halo` |
| Flicker | How much of the light can go away for a moment, such as 0.25 for a flame. Without it the light is steady. | 0 to 1 | `flicker` |
| Flicker speed | How often a flickering light changes in one second. Without it, this is 3. | 0.1 to 5 | `changesPerSecond` |
| Cone | How wide the cone of light is in 3D, from one side to the other, in degrees. Without it, the lamp shines to all sides, as it always does in 2D. | 1 to 180 | `coneDegrees` |
| Cone edge | Which part of the cone gets softly darker toward its edge. 0 is a sharp edge, and 1 fades from the middle on. Without it, this is 0.5. | 0 to 1 | `coneSoftness` |
| Raised | How far the cone is raised from straight down, in degrees. 0 shines down, which also counts without this value, 90 along the ground, and 180 up. | 0 to 180 | `raisedDegrees` |
| Aim | Which way a raised cone points, seen from above, in degrees. 0 is right, 90 away from the viewer, 180 left and 270 toward the viewer. Without it, it points in the direction that the game gives the effect, such as the front of a car. | 0 to 360 | `aimDegrees` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Shake, freeze and flash

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Shaking | How far the view shakes to each side at first. It gets weaker until "Goes on for" are over. | 0 to 100, by chance | `shake` |
| Flash | How much of the picture the flash covers at first. 1 hides it. It fades until "Goes on for" are over. | 0 to 1, by chance | `flash` |
| Color | The name of the color of the flash. Without it, the flash is white. | A color of the effect | `color` |
| Goes on for | How long it takes, in seconds. A freeze has a time of its own. | 0.01 to 60 | `seconds` |
| Freeze | For how long the figures of the game stand still, in seconds, such as 0.08 for a heavy hit. Only the effects go on then. A hit feels stronger when the shake starts after it. | 0 to 0.5, by chance | `freeze` |
| Zoom | How much larger the view gets at first, such as 0.05. It goes back until "Goes on for" are over. Pixel art stays as it is, and so does the view for players who want calm effects. | 0 to 0.5, by chance | `zoom` |
| Black and white | How much of the picture is only black and white with hard edges until "Goes on for" are over. 1 is all of it. It counts as a flash, and players who want calm effects never see it. Keep "Goes on for" short, such as 0.08. | 0 to 1, by chance | `blackAndWhite` |
| Swap black and white | Whether black and white change places, so that what is bright gets black. It needs "Black and white". | On or off | `isSwapped` |
| Slow motor | How strongly the slow motor of the gamepad runs until "Goes on for" are over, which is felt as a heavy shudder, such as 0.8 for a blow. Keep "Goes on for" at 0.08 or more, or little is felt. | 0 to 1, by chance | `vibrateSlow` |
| Quick motor | The same for the quick motor, which is felt as a fine buzz, such as for metal. | 0 to 1, by chance | `vibrateQuick` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Sound

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Sound | The sound: a WAV file, or the file of an effect that is only heard, such as effects/sounds/far-thunder.json. When the effect is copied into a game, its sounds are copied too. | A sound of the library | `file` |
| Volume | How loud it is. 1 is as in the file, which also counts without this value. | 0 to 1, by chance | `volume` |
| Pitch | How high and fast it sounds. 1 is as in the file, and 2 one octave higher. | 0.25 to 4, by chance | `pitch` |
| Again after | After how many seconds it plays again, again and again until the game ends the effect, such as \[1.8, 2.6] for a fire that crackles. Without it, it plays once. | 0.1 to 600, by chance | `repeatAfter` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Bent air

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Form | How it bends: "Fire" swings and rises like the air above a fire, and "Ring" is a ring at the edge, like a lens. A ring that grows is a blast. | Heat, Ring | `form` |
| Strength | How far the picture moves where it bends the most. Below 0, a ring pulls it inward. A curve goes on for "Goes on for". | -100 to 100, by chance or over time | `strength` |
| Size | How wide it is. A curve goes on for "Goes on for", such as "Swell" for a ring that runs outward. | 0 to 1000, by chance or over time | `size` |
| Height | How high it is for its width. 1 is as high as wide, which also counts without this value. | 0.1 to 10 | `heightForWidth` |
| Goes on for | For how long it bends, in seconds. Without it, it bends until the game ends the effect. | 0.01 to 600 | `seconds` |
| Ring width | How wide the ring is, as a part of the way from its middle to its edge. Without it, this is 0.4. | 0.01 to 1 | `ringWidth` |
| Wave length | How long the waves of heat are. Without it, this is 0.5. | 0.01 to 100 | `waveLength` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Numbers and words

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Word | What it says when the game gives no number or word, such as "Miss". Without it, nothing is seen then. | A word or a number | `text` |
| Color | The name of the color. | A color of the effect | `color` |
| Edge color | The name of the color of the edge around the letters. Without it, that is a very dark shade of the color. | A color of the effect | `edgeColor` |
| Size | How high the letters are. They are never too small to read. A curve goes on for "Goes on for", such as "Pop" for a word that jumps out. | 0.01 to 100, by chance or over time | `size` |
| Opacity | How solid it is. A curve goes on for "Goes on for". Without it, it is solid at first and fades at its end. | 0 to 1, by chance or over time | `opacity` |
| Goes on for | For how long it is there, in seconds. | 0.1 to 60 | `seconds` |
| Upward | How fast it flies up at first, in units each second. | -1000 to 1000, by chance | `upwardSpeed` |
| Sideways | How fast it flies to one of the two sides, in units each second. | 0 to 1000, by chance | `sidewaysSpeed` |
| Gravity | How strongly it is pulled down: how much faster it falls each second. | 0 to 1000, by chance | `gravity` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Marks that stay

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Form | The pattern: a "Scorch" is burned and ragged, a "Crack" runs to all sides, and a "Hole" is that of a bullet. | Scorch, Crack, Hole | `form` |
| Color | The name of the color: that of the edge of a scorch, or of the dark gaps of the others. | A color of the effect | `color` |
| Bright color | The name of the other color: that of the middle of a scorch, or of the pale edges of the others. Without it, it has one color. | A color of the effect | `hotColor` |
| Fire color | The name of the color of the embers in a scorch. It needs "Fire". | A color of the effect | `glowColor` |
| Fire | How much of a scorch still glows at first. It goes out within the first two seconds. It needs "Fire color". | 0 to 1 | `heat` |
| Size | How wide it is. | 0 to 1000, by chance | `size` |
| Opacity | How solid it is until it fades. | 0 to 1, by chance | `opacity` |
| Goes on for | For how long it stays, in seconds. It fades in the last fifth of that time. It goes earlier when there are too many marks. | 0.1 to 600 | `seconds` |
| On a wall | Whether it is on a wall. In 3D, the wall looks in the direction that the game gives the effect, and in 2D it faces the viewer. Without it, the mark is on the ground. | On or off | `onWall` |
| Depth | How far above and below its place the ground can be in 3D. The mark follows it so far. Without it, this is a third of its size. | 0.01 to 100 | `depth` |
| Ragged edge | How ragged a scorch or a hole is, from 0 for round to 1. Without it, this is 0.6. | 0 to 1 | `ragged` |
| Rays | Into how many directions a crack runs. Without it, there are 6. | 2 to 9, whole | `rays` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Changes to a figure

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Form | What changes: a "Flash" covers the figure with one color, an "Outline" is a line around it, "Copies" stay behind it when it moves fast, and a "Color everywhere" covers it with a pattern, such as frost. With "Dissolve" it goes or comes bit by bit, a "Hologram" is made of light, a "Signal" is a bad one, in "Light" it is seen only where a lamp shines, a "Scan" shows it for a moment where a line of light passes, and a "Shimmer" only bends what is behind it. | Flash, Outline, Copies, Tint, Dissolve, Hologram, Signal, Light, Scan, Shimmer | `form` |
| Color | The name of the color. When something dissolves or is scanned, it is that of the glowing border, and for a hologram that of its light. | A color of the effect | `color` |
| Goes on for | For how long it is there, in seconds. Without it, it is there until the game ends the effect. | 0.02 to 600 | `seconds` |
| Opacity | How solid it is. A curve goes on for "Goes on for". | 0 to 1, by chance or over time | `opacity` |
| Line | How wide an outline is, in units of the world. Without it, this is 0.06. | 0 to 10 | `lineWidth` |
| Through walls | Whether the figure shows through walls in 3D, in a dark shade of the color with an outline, so that nobody loses it. | On or off | `throughWalls` |
| Copies | How many copies there are. Without it, there are 5. | 1 to 12, whole | `copies` |
| Time between | How many seconds each copy is behind the one before it. Without it, this is 0.03. | 0.01 to 1 | `gap` |
| Pattern | The pattern of a tint, or the one in which something dissolves or is scanned. Without it, these are "Clouds". | Clouds, Flames, Waves, Swirl, Sparks, Frost, Cracks, Crystals, Honeycomb, Scales, Net, Bubbles, Stars, Crosses, Arrows, Runes, Rune ring, Seal, Rings, Rays, Spiral, Strands, Pulses, Drips, Gleam, Falls | `pattern` |
| Second pattern | A second pattern. "Mixed" says how the two come together. | Clouds, Flames, Waves, Swirl, Sparks, Frost, Cracks, Crystals, Honeycomb, Scales, Net, Bubbles, Stars, Crosses, Arrows, Runes, Rune ring, Seal, Rings, Rays, Spiral, Strands, Pulses, Drips, Gleam, Falls | `secondPattern` |
| Mixed | How the two patterns come together: only where "Both" are, wherever "Either" is, the first "Without" the second, or the second one "Bends" the first. Without it, this is "Both". | Both, Either, Without, Bends | `mix` |
| How fine | How often the pattern comes in one unit of the world. Without it, this is 2. | 0.1 to 50 | `repeat` |
| How fine, second | The same for the second pattern. Without it, this is 2. | 0.1 to 50 | `secondRepeat` |
| Bright color | The name of the color where the pattern of a tint, the border of what dissolves, or the light of a hologram is brightest. Without it, it has one color. | A color of the effect | `hotColor` |
| Flow up | How fast the pattern of a tint moves up, in units each second. Below 0 it moves down. | -20 to 20 | `flowUp` |
| Between the lines | How much of the color of a tint is also between the lines of its pattern. Without it, this is 0.4. | 0 to 1 | `fill` |
| Grows for | How long it takes until the pattern or the change is all there, in seconds. When the effect ends, it goes the same way back. Without it, it is there at once. | 0.01 to 60 | `growSeconds` |
| Grows how | How the pattern grows: in uneven "Spots", "Outward", "Upward", in whole "Pieces" or "Around" the middle. Without it, it grows in "Spots". | Spots, Outward, Upward, Pieces, Around | `grows` |
| Own light | How much a tint, or the border of what dissolves, shines by itself, such as fire. Without it, a tint is as dark as the world around it, and a border shines fully. | 0 to 1 | `glows` |
| How much is there | How much of a thing is there that dissolves. A curve goes on for "Goes on for": "Fade" lets it go, which also counts without this value, and "Grow" lets it come. For a scan, it is how far the line has come, and without it, that is "Grow". | 0 to 1, by chance or over time | `grown` |
| Begins at | Which places of a thing go first when it dissolves, or where a scan begins: uneven "Spots", the "Top", the "Bottom", the "Left", the "Right", or the place of the "Hit", which is that of the effect. Without it, these are "Spots", and a scan begins at the "Top". | Spots, Top, Bottom, Left, Right, Hit | `from` |
| Glowing edge | How wide the glowing border is, as a part of the height of the thing. 0 has none. Without it, this is 0.12. | 0 to 1 | `edgeWidth` |
| Ragged edge | How much the pattern changes the border, from 0 for a smooth one to 1. In "Spots", it makes no difference. Without it, this is 0.3. | 0 to 1 | `ragged` |
| Gets black | How dark a thing gets beside the border before it dissolves, such as 0.9 for something that burns. | 0 to 1 | `blackens` |
| Halo | How strong the soft light around the border or the light of a thing is, in a game with effects of light. | 0 to 1 | `halo` |
| Importance | What is left out first when very many effects run at once: "Low" goes first and "High" last. Without it, puffs, lamps, bends and marks are low, particles, pieces and ribbons are medium, and shapes, beams, words and looks are high. | Low, Medium, High | `importance` |

## Effects without parts

The sky, water, weather, a sound and some others have no parts. Their values are on the page "Every number".

### Mood

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Light | The name of the color of the light that is everywhere. Something white looks exactly like it. Without it, there is full light. | A color of the effect | `light` |
| Color everywhere | The name of a color by which all others are multiplied, such as a pale orange for something warm. | A color of the effect | `tint` |
| Colorfulness | How strong the colors are. 0 is gray, 1 changes nothing, and more is stronger. | 0 to 5 | `colorfulness` |
| Contrast | How far bright and dark are apart. 1 changes nothing. | 0 to 5 | `contrast` |
| Dark corners | How much darker the corners of the picture are. 1 makes them black. | 0 to 1 | `darkCorners` |

### Sky

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Time of day | The time of the day in hours, such as 6 for sunrise, 18 for sunset and 24 for midnight. The sky, the light and the shadows then follow from it, and the file has no colors for them. Without it, the file must have "Top", "Horizon", "Below", "Horizon reaches", "Sun", "Light of the sun", "Height of the sun", "Shade" and "Light in the shade". | 0 to 24 | `hour` |
| A day lasts | How many seconds a whole day takes. Without it, the time stands still. It needs "Time of day", which says when the day begins. | 1 to 86400 | `daySeconds` |
| Top | The name of the color straight up. | A color of the effect | `top` |
| Horizon | The name of the color at the horizon. The haze and the fog on the ground have it too. | A color of the effect | `horizon` |
| Below | The name of the color below the horizon. | A color of the effect | `below` |
| Horizon reaches | How high the color of the horizon reaches, in degrees. | 0.1 to 90 | `horizonDegrees` |
| Haze | How much the haze hides very far away. 1 hides everything there, and without it there is no haze. | 0 to 1 | `haze` |
| Haze: begins after | How far from the camera the haze begins. | 0 to 100000 | `hazeStart` |
| Haze: half hidden | How much farther away half is hidden. Without it, this is 100. | 0.01 to 100000 | `hazeHalf` |
| Sun | The name of the color of the sun. | A color of the effect | `sun` |
| Light of the sun | How strong the sun is. With "Time of day", it is that at noon, and without it 0.85 then. | 0 to 10 | `sunStrength` |
| Height of the sun | How high the sun stands above the horizon, in degrees. With "Time of day", it is that at noon, and without it 55 then. | 1 to 90 | `sunDegrees` |
| Side of the sun | Where the sun stands, in degrees. 0 is to the right (+X), 90 away from the viewer (-Z), and 180 to the left. With "Time of day", it is that at noon. Seen from the viewer, the sun rises 90 degrees to the left of that and sets 90 degrees to the right. Without it, the sun is behind the viewer on the left. | -360 to 360 | `sunToward` |
| Width of the sun | How wide the sun in the sky is, in degrees. The real one has 0.5, which looks small. Without it, no sun is seen, but with "Time of day" it has 2. | 0.1 to 90 | `sunWidth` |
| Glow of the sun | How strong the glow in the sky around the sun is. Without it, this is 1. It needs "Width of the sun" or "Time of day". | 0 to 5 | `sunGlow` |
| Shade | The name of the color of the light in the shade. | A color of the effect | `shade` |
| Light in the shade | How much light there is in the shade. With "Time of day", it is that at noon, and without it 0.42 then. | 0 to 10 | `shadeStrength` |
| Light of the moon | How strong the light of the moon is at midnight. Without it, this is 0.28. It needs "Time of day", because a moon stands opposite the sun. | 0 to 10 | `moonStrength` |
| Width of the moon | How wide the moon is, in degrees. Without it, this is 3. It needs "Time of day". | 0.1 to 90 | `moonWidth` |
| Phase of the moon | The phase of the moon: 0 is a new moon, 0.25 the first half, 0.5 a full moon, and 1 the next new one. Without it, the moon is full. It needs "Time of day". | 0 to 1 | `moonPhase` |
| Stars | How bright the stars are. 1 is a clear night. With "Time of day", they are seen only at night, and this is 1 without it. Without both, there are none. | 0 to 5 | `stars` |
| How many stars | How many stars there are. 1 is a sky far from any town. Without it, this is 0.6. | 0 to 1 | `starAmount` |
| Twinkling | How much the stars twinkle. Without it, this is 0.4. | 0 to 1 | `starTwinkle` |
| Milky way | How bright the band of the Milky Way is. Without it, this is 0.4. | 0 to 1 | `milkyWay` |
| Clouds | How much of the sky the clouds cover. 0.4 is a fine day and 1 a gray one. With "Time of day", many clouds take light from the sun. Without it, there are none. | 0 to 1 | `clouds` |
| Cloud size | How large the clouds are. 2 is twice as wide. Without it, this is 1. | 0.05 to 20 | `cloudSize` |
| Cloud softness | How soft the clouds are. 0 is heaps with a clear edge, and 1 thin veils. Without it, this is 0.2. | 0 to 1 | `cloudSoftness` |
| Cloud thickness | How thick the clouds are. With 0, one sees through them, and with 1 they are dark in their middle. Without it, this is 0.6. | 0 to 1 | `cloudThickness` |
| Cloud speed | How fast the clouds move. 1 is a light wind, which also counts without this value. | 0 to 100 | `cloudSpeed` |
| Clouds move to | Where the clouds move to, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z). Without it, this is 0. | -360 to 360 | `cloudDegrees` |
| Clouds in light | The name of the color of the clouds where they have light. Without it, they are white. With "Time of day", the time says it. | A color of the effect | `cloudColor` |
| Clouds in shade | The name of the color of the clouds where they have no light. Without it, this is a gray blue. With "Time of day", the time says it. | A color of the effect | `cloudShade` |
| Northern lights | How strong the northern lights are. 1 is a good night for them. Without it, there are none. | 0 to 5 | `northernLights` |
| Lower color | The name of the color of the northern lights at their lower edge. Without it, this is a green. | A color of the effect | `northernLow` |
| Upper color | The name of the color of the northern lights high up. Without it, this is a violet. | A color of the effect | `northernHigh` |
| Shooting stars | About how many shooting stars come in one minute. Without it, there are none. | 0 to 120 | `shootingStars` |
| Rainbow | How strong the rainbow is. It stands opposite the sun, and only as high as the sun is low. Without it, there is none. It needs "Width of the sun" or "Time of day". | 0 to 1 | `rainbow` |
| Ground fog | How much the fog on the ground hides at most. 1 hides everything in it. Without it, there is no fog. | 0 to 1 | `groundFog` |
| Fog top | Up to which height the fog on the ground is dense, as a height of the world. Without it, this is 0. | -10000 to 10000 | `fogTop` |
| Fog fades above | How much higher than "Fog top" the fog is half as dense, in units. Without it, this is 1. | 0.01 to 10000 | `fogHeight` |
| Half hidden after | On which way through the dense fog half of everything is hidden, in units. Without it, this is 12. | 0.01 to 100000 | `fogHalf` |
| Banks of fog | How uneven the fog is. 0 is the same everywhere, and 1 banks with clear air between them. Without it, this is 0.5. | 0 to 1 | `fogLumps` |
| Fog speed | How fast the fog moves to the right, in units each second. Without it, this is 0.3. | 0 to 1000 | `fogSpeed` |
| Fog color | The name of the color of the fog on the ground. Without it, it has that of the horizon. | A color of the effect | `fogColor` |
| Sunbeams | How bright the beams of light in the air are, such as below trees or behind a window. They are seen only where something throws a shadow. Without it, there are none. | 0 to 5 | `sunbeams` |
| Beams reach | How far from the camera the beams are seen, in units. Less makes them finer. Without it, this is 40. | 0.1 to 10000 | `beamReach` |
| Dust | How much dust hangs in the beams. 1 is an old attic. Without it, the air is clean. | 0 to 1 | `beamDust` |

### Bright light

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Brightness | How bright the picture is, like the exposure of a camera. 1 changes nothing, which also counts without this value. | 0 to 1000 | `brightness` |
| White from | How many times brighter than white something must be to become the brightest that a screen can show. More shows more differences between bright things, but makes white a little darker. Without it, this is 6. | 1 to 1000 | `whiteFrom` |
| Glare strength | How much very bright things glare over the picture, as they do in the eye. Without it, this is 0.1. | 0 to 1 | `glareStrength` |
| Glare from | How bright something must be to glare. 1 is white, which also counts without this value. | 0 to 1000 | `glareFrom` |
| Sun brightness | How many times brighter than white the sun in the sky is. The game needs a sky and a light for it. Without it, no sun is seen. | 0 to 1000 | `sunBrightness` |
| Height of the sun | How wide the sun is, in degrees. Without it, this is 2. | 0.1 to 90 | `sunDegrees` |
| Eyes | How much the eyes get used to dark and bright places. 1 makes a night as bright as a day in the end, and without it they never change. | 0 to 1 | `eyes` |
| Seconds to dark | How long the eyes need until they see well in the dark, in seconds. Without it, this is 3. | 0 to 600 | `secondsToDark` |
| Seconds to bright | How long the eyes need until bright light does not dazzle anymore, in seconds. Without it, this is 1. | 0 to 600 | `secondsToBright` |
| Most brighter | How many times brighter the eyes can make a dark picture. Without it, this is 8. | 1 to 1000 | `mostBrighter` |
| Most darker | How many times darker the eyes can make a bright picture. Without it, this is 8. | 1 to 1000 | `mostDarker` |

### Blur

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Sharp until | How far from the camera the blur begins. Everything nearer is sharp. | 0.01 to 100000 | `sharpUntil` |
| Strength | How strong the blur is far away. A lot of it makes a world look like a small model. | 0 to 1 | `strength` |
| Moves to | Where the blur begins when the game moves the focus. Without it, there is only one place for the focus. | 0.01 to 100000 | `movesTo` |
| Move seconds | How long the focus takes to move, in seconds. Without it, this is 1. | 0 to 600 | `moveSeconds` |

### Screen

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Form | What the picture looks like: an old "Tv", a broken "Signal", an old "Film", color "Colors apart", "Danger" that creeps in from the edges, "Night vision", a "Fisheye", "Big pixels", or "Rain" or "Frost" on the lens. A game can use several at once. | Tv, Signal, Film, Fringes, Danger, Night vision, Fisheye, Big pixels, Rain, Frost | `form` |
| Strength | How much of it is seen. 1 is all of it, which also counts without this value. | 0 to 1 | `strength` |
| Grows for | How long it takes to come and to go when the game shows or hides it, in seconds. Without it, that happens at once. | 0.01 to 60 | `growSeconds` |
| Texts change too | Whether texts and menus on the screen change too. That looks more like one real screen, but they are harder to read. Without it, they stay as they are. | On or off | `coversTexts` |
| Color | The name of the color: of the danger, of an old film, of the light of night vision, or of the frost. | A color of the effect | `color` |
| Curved screen | How curved the screen of an old TV is. Without it, this is 0.5. | 0 to 1 | `curve` |
| Dark lines | How dark the lines between the rows of an old TV are. Without it, this is 0.5. | 0 to 1 | `lines` |
| How many lines | How many rows an old TV has. A small window shows fewer. Without it, there are 240. | 60 to 540, whole | `lineCount` |
| Softness | How soft the picture of an old TV is. Without it, this is 0.5. | 0 to 1 | `softness` |
| Color stripes | How clearly the red, green and blue stripes of an old TV are seen. Without it, this is 0.4. | 0 to 1 | `stripes` |
| Moving band | How clearly a slightly brighter band moves down an old TV. Without it, this is 0.4. | 0 to 1 | `band` |
| Dark edge | How dark the edge of an old TV or film is. Without it, this is 0.5. | 0 to 1 | `darkEdge` |
| Rows slip | How far the rows of a broken signal slip to the side. Without it, this is 0.6. | 0 to 1 | `slip` |
| Colors apart | How far the colors of a broken signal come apart. Without it, this is 0.5. | 0 to 1 | `fringes` |
| Wrong blocks | How many blocks of a broken signal are wrong. Without it, this is 0.5. | 0 to 1 | `blocks` |
| Grain | How much grain an old film or night vision has. Without it, this is 0.5. | 0 to 1 | `grain` |
| Scratches | How many scratches and how much dust an old film has. Without it, this is 0.5. | 0 to 1 | `scratches` |
| Unsteady | How unsteady the picture and the light of an old film are. Without it, this is 0.5. | 0 to 1 | `unrest` |
| In the middle | How much of the color fringes is also seen near the middle of the picture. Without it, they are only at the edge. | 0 to 1 | `inMiddle` |
| Reach | How far the danger reaches into the picture. Without it, this is 0.5. | 0 to 1 | `reach` |
| Ragged edge | How ragged the border of the danger is. Without it, this is 0.6. | 0 to 1 | `ragged` |
| Beats a second | How many times in one second the danger beats like a heart. Without it, this is 1. | 0 to 2 | `beats` |
| Strength of beat | How strong the beat of the danger is. Without it, this is 0.6. | 0 to 1 | `beatStrength` |
| Brighter dark | How much brighter night vision makes dark places. Without it, this is 0.6. | 0 to 1 | `boost` |
| Round glasses | How much of the round, dark edge of the glasses for night vision is seen. Without it, this is 1. | 0 to 1 | `glasses` |
| Rows of pixels | How many big pixels are above each other. Fewer are larger. Without it, there are 180. | 8 to 1080, whole | `rows` |
| Steps of color | How many steps of brightness red, green and blue have with big pixels. A few look like a very old game. Without it, they keep all of them. | 2 to 64, whole | `colorSteps` |
| Size of drops | How large the drops of the rain are. 1 is a normal size, which also counts without this value. | 0.25 to 4 | `dropSize` |
| Drop speed | How fast the drops of the rain run down. 1 is normal, which also counts without this value. | 0 to 3 | `dropSpeed` |
| Mist | How misty the lens is between the drops of the rain. Without it, this is 0.5. | 0 to 1 | `mist` |
| Needles of ice | How clearly the needles of the frost are seen. Without it, this is 0.7. | 0 to 1 | `needles` |
| Thickness | How much the frost hides. 0 is clear ice. Without it, this is 0.8. | 0 to 1 | `thickness` |

### Change

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Form | How the old picture becomes the new one: a soft "Fade", a "Circle" or a "Wipe" with the new one, "Big pixels" that grow and shrink again, "Melting" like wax, the slats of "Blinds", a "Slash" that cuts it in two, "Burning" like paper, "Shattering" like glass, or "Tv off", as when an old TV goes out. | Fade, Circle, Wipe, Big pixels, Melting, Blinds, Slash, Burning, Shattering, Tv off | `form` |
| Goes on for | How long it takes, in seconds. Players wait for it, so about 1 is often right. | 0.1 to 30 | `seconds` |
| Color | The name of the color of the border between both pictures, or of the light of a slash or a fire. | A color of the effect | `color` |
| Bright color | The name of the color where the border is brightest. For a TV that goes out, it is that of its light. | A color of the effect | `hotColor` |
| Color between | The name of a color that covers the old picture before the new one comes, such as black. Without it, the new one comes at once. | A color of the effect | `between` |
| Glowing edge | How wide the glowing border between both pictures is. 0 has none. Without it, this is 0.3. | 0 to 1 | `edgeWidth` |
| Side | The side that changes first, in degrees: 0 is the right, 90 the top, 180 the left and 270 the bottom. A slash cuts across it. Without it, this is 180. | 0 to 360 | `fromDegrees` |
| How many | How many slats the blinds have, how many columns run down, how many pixels are left at the largest, or how fine the border of a fire is. | 1 to 64, whole | `count` |
| Sound | The sound that the game plays when it starts: a WAV file, or the file of an effect that is only heard. When the change is copied into a game, its sound is copied too. | A sound of the library | `sound` |

### Water

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Deep color | The name of the color of water that is so deep that nobody sees its ground. It also says which light goes first: red in blue and green water, and blue in brown water. | A color of the effect | `deepColor` |
| Clear distance | On which way through the water half of the light gets lost, in units. A clear lake has 2 or more, and a muddy pond 0.1. | 0.001 to 100000 | `clearDistance` |
| Mirror | How strongly the water mirrors. 1 is as real water does, which also counts without this value, but in a flat view 0.55 does. With 0, the world is not drawn a second time. | 0 to 1 | `mirror` |
| Mirror size | How wide and high the picture in the mirror is, as a part of the whole picture. Very calm water needs more than ripples do. Without it, this is 0.5. | 0.1 to 1 | `mirrorSize` |
| Ripple strength | How steep the ripples are. 0 is water like glass, and 1 a windy day. | 0 to 1 | `rippleStrength` |
| Ripple size | How long the largest ripples are, in units. There are smaller ones on them. Without it, this is 1.2, and in a flat view 0.8. | 0.01 to 1000 | `rippleSize` |
| Ripple speed | How fast the ripples run. 1 is as fast as real ones when a unit is a meter. Without it, this is 0.7, and in a flat view 1. | 0 to 100 | `rippleSpeed` |
| Gusts | How much the wind comes in gusts. With 0, the ripples are the same everywhere, and with 1, some places are quite smooth. Without it, this is 0.6. | 0 to 1 | `gusts` |
| Between gusts | How wide a gust is, in units. Without it, this is 9. | 0.1 to 10000 | `gustSize` |
| Bending | How much ripples and rings bend the ground that is seen through the water. 1 is as real water does, which also counts without this value. In a flat view, it is how far everything under water sways, and 0.3 without this value. | 0 to 1 | `bending` |
| Glitter | How strongly the sun and lamps glitter on the water. 1 is as on real water, which also counts without this value. | 0 to 10 | `glitter` |
| Shore depth | How deep the water is where its edge has faded in, in units. 0 gives the shore a hard line. Without it, this is 0.08. | 0 to 1000 | `shoreDepth` |
| Ring speed | How far rings run over the water in one second, in units. In a flat view, it is how fast the waves of a splash run. Without it, this is 1.5, and in a flat view 5. | 0.01 to 1000 | `ringSpeed` |
| Ring half seconds | After how many seconds rings are half as high. Mud has little, and a calm pool much. Without it, this is 1.2, and in a flat view 0.9. | 0.01 to 600 | `ringHalfSeconds` |
| Light patterns | How strong the net of light is that the sun throws through the ripples onto the ground. It is seen only where the sun shines and the water is not deep. 1 is as in a pool at noon. Without it, there is none, and the water costs less. | 0 to 1 | `lightPatterns` |
| Wave height | How high the large waves of a sea are, from the valley to the top, in units. A few are higher. Without it, the water has only ripples. It needs "Wave length", and can be at most a seventh of it, because higher waves break. | 0 to 1000 | `waveHeight` |
| Wave length | How far it is from the top of one large wave to the next, in units. There are smaller waves between them. Long waves run faster, as real ones do. It is needed with "Wave height". | 0.1 to 10000 | `waveLength` |
| Wave steepness | How sharp the tops of the waves are. 0 is round, and 1 is as sharp as in a storm, which also makes foam. Without it, this is 0.6. | 0 to 1 | `waveSteepness` |
| Wave degrees | Where the waves run to, in degrees. 0 is to the right (+X), and 90 away from the viewer (-Z). Without it, this is 0. | -360 to 360 | `waveDegrees` |
| Wave spread | How much the directions of the waves differ, in degrees. With 0, they are long straight lines, and with 180, the sea is without order. Without it, this is 60. | 0 to 360 | `waveSpread` |
| Flow speed | How fast a river flows where it is as wide as usual, in units each second. It is faster in the middle and in narrow places. A quiet river has 0.6 and rapids 3. The game brings the way of the river. In a flat view, it is how fast the ripples and the light drift to the right. Without it, the water stands still. | 0 to 100 | `flowSpeed` |
| Foam | How much foam there is on the tops of steep waves, behind rocks and below falls. In a flat view, splashes and steep waves make it. Without it, this is 1, and in a flat view 0.6. | 0 to 3 | `foam` |
| Foam color | The name of the color of foam. Without it, it is nearly white. | A color of the effect | `foamColor` |
| Crest color | The name of the color of the light that comes through the thin tops of waves. Without it, this is a green blue. | A color of the effect | `crestColor` |
| Color of the line | The name of the color of the line along the surface and of the light in the water. Only a flat view uses it. Without it, this is a pale blue. | A color of the effect | `lineColor` |
| Color everywhere | How much of the deep color is everywhere under water, also right below the surface. Only a flat view uses it. Without it, this is 0.3. | 0 to 1 | `tint` |
| Mirror reaches | How far below the surface the mirror picture is only half as strong, in units. Only a flat view uses it. Without it, this is 2. | 0.01 to 10000 | `mirrorReach` |
| Seen from above | How high the surface is in the picture when one sees it from slightly above, in units. Without it, one sees the water exactly from the side. Only a flat view uses it. | 0 to 1000 | `surfaceDepth` |
| Beams of light | How strong the beams of light are that come down through the surface. Only a flat view uses it. Without it, there are none. | 0 to 1 | `beams` |
| Height of splashes | How high the highest drop of a splash flies, as a part of how far down the thing fell. 1 is as high, which also counts without this value, and 0 makes only waves. Only a flat view uses it. | 0 to 5 | `splash` |

### Material

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Color | The name of its color. For metal, it is the color of what the metal mirrors, and for glass the color of the light that comes through. | A color of the effect | `color` |
| Roughness | How rough the surface is. 0 is a mirror, 0.3 is satin and 1 is chalk. | 0 to 1 | `roughness` |
| Metalness | How much of it is metal. Real things have 0 or 1, and metal under dust something between. Without it, it is no metal. | 0 to 1 | `metalness` |
| Coat | How much of it has a clear, smooth coat, such as the varnish on wood or the paint of a car. Without it, there is none. | 0 to 1 | `coat` |
| Pattern | What covers it: "Wood" with rings and fibers, "Scratches", "Brushed" metal, "Stone", "Cracks" that can glow, "Lava" that moves, or "Gravel", "Grass", "Paving" and "Soil" for the ground. It is worked out while it is drawn, so it has no seams. Without it, there is one color. | Wood, Scratches, Brushed, Stone, Cracks, Gravel, Grass, Paving, Soil, Lava | `pattern` |
| Pattern color | The name of the second color of the pattern, such as the dark rings of wood or the gaps between paving stones. It is needed with "Pattern". | A color of the effect | `patternColor` |
| Pattern strength | How strongly the colors of the pattern differ. Without it, this is 1. | 0 to 1 | `patternStrength` |
| Pattern size | How large the pattern is, in units: a ring of wood, a scratch, a pebble, the height of a row of stones, a plate between cracks, or a bump. Without it, this is 0.1. | 0.001 to 1000 | `patternSize` |
| Bumps | How deep the bumps of the pattern are. 1 is usual. Without a pattern, they make the surface uneven, such as hammered metal. Without it, it is smooth. | 0 to 4 | `bumps` |
| Wetness | How wet it is. Wet things are darker and smoother, and water stands in the low places of the ground. A game can change it, such as when it rains. Without it, it is dry. | 0 to 1 | `wetness` |
| Fire color | The name of the color in which it shines by itself. With "Cracks" and "Lava", only the cracks do. It is needed with "Glow strength". | A color of the effect | `glowColor` |
| Glow strength | How strongly it shines by itself. 1 has its color even in the dark, and more needs a game with bright light. It lights nothing else, so put a lamp beside it. Without it, it does not shine. | 0 to 100 | `glowStrength` |
| Flow speed | How fast lava moves. 1 is slow, as real lava with a crust. Without it, this is 1. | 0 to 20 | `flowSpeed` |
| See through | How clear it is: 1 is glass, and less looks as if there was milk in it. Without it, nobody sees through. | 0 to 1 | `clearness` |
| Thickness | How thick the glass is, in units. A solid ball is as thick as it is wide, and a bottle only as its wall. Without it, this is 0.1. | 0.001 to 1000 | `thickness` |
| Bending | How strongly glass bends what is behind it. 0 is not at all, 1 is glass, and 3 is diamond. Without it, this is 1. | 0 to 3 | `bending` |

### Wind

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Speed | How fast it blows on average, in units each second. In meters, 3 is a light breeze, 8 is fresh and 20 is a storm. | 0 to 100 | `speed` |
| Degrees | Where it blows to, seen from above, in degrees. 0 is right, which also counts without this value, 90 away from the viewer, 180 left and 270 toward the viewer. | 0 to 360 | `degrees` |
| Gusts | How uneven it is. 0 is the same wind everywhere, and 1 has calm places and gusts of almost twice the speed. Without it, this is 0.5. | 0 to 1 | `gusts` |
| Between gusts | About how far it is from one gust to the next, in units. Without it, this is 14. | 0.1 to 1000 | `gustSize` |
| Haze | How much of what is far away the dust hides that it carries, such as the sand of a storm. 1 hides all of it. It takes the place of the haze of a sky. Without it, the wind carries nothing that hides the view. | 0 to 1 | `haze` |
| Color of the haze | The name of the color of that dust. It is needed with "Haze". | A color of the effect | `hazeColor` |
| Haze: begins after | How far from the viewer the dust begins to hide things, in units. Without it, it begins at once. | 0 to 10000 | `hazeStart` |
| Haze: half hidden | After how many more units the dust hides half of what it can hide. Without it, this is 10. | 0.1 to 10000 | `hazeHalf` |

### Grass

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Color at the ground | The name of the color of the blades at the ground, where little light arrives. | A color of the effect | `rootColor` |
| Color of the tips | The name of the color of the blades at their tips. | A color of the effect | `tipColor` |
| Color of dry ones | The name of the color of dry blades at their tips. It is needed with "How many are dry". | A color of the effect | `dryColor` |
| How many are dry | How many of the blades are dry. 1 is all of them. Without it, none are. | 0 to 1 | `dryness` |
| Amount | How much of the grass there is. 0 is none, and 1 every blade that the game planted, which also counts without this value. | 0 to 1 | `amount` |
| Height | How long the longest blades are, in units. | 0.001 to 100 | `height` |
| Shorter ones | How much shorter others are. 0 is all the same, and 1 has some that hardly come out of the ground. Without it, this is 0.5. | 0 to 1 | `heightDifference` |
| Width | How wide a blade is at the ground, in units. A tenth or a twentieth of "Height" looks right. | 0.0001 to 10 | `width` |
| Softness | How far the wind bends it. 0 is stiff and 1 is soft. Without it, this is 0.7. | 0 to 1 | `softness` |
| Lean | How far the blades lean to all sides without wind. 0 is upright, and 1 hangs down. Without it, this is 0.4. | 0 to 1 | `lean` |
| Shine | How much brighter the blades get when the wind bends them. It shows gusts from far away. Without it, this is 0.5. | 0 to 1 | `shine` |
| All blades up to | Up to which distance from the viewer all blades are drawn, in units. Farther away, there are fewer and wider ones. It decides most about how much time the grass costs. Without it, this is 10. | 0.1 to 1000 | `fullDistance` |
| Reach | How far from the viewer the last blades sink into the ground, in units. Beyond it, only the ground is seen, so give it the color of the grass. Without it, this is 90. | 0.1 to 10000 | `reach` |

### Weather

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Kind | What falls: "Rain", "Hail", "Snow" or "Ash". Rain makes the world wet, and the others make it white or gray. With "Fog", nothing falls, and fog lies on the ground. It is only for a flat view. | Rain, Hail, Snow, Ash, Fog | `kind` |
| Amount | How much falls. 0 is nothing, 0.2 a drizzle and 1 a downpour or a blizzard. For "Fog", it is how much the fog hides. | 0 to 1 | `amount` |
| Size of drops | How large the drops or flakes are. 1 is the usual size of their kind, which also counts without this value. | 0.1 to 10 | `dropSize` |
| Fall speed | How fast they fall. 1 is the usual speed of their kind, which also counts without this value. | 0.1 to 10 | `fallSpeed` |
| Sway | How far flakes of snow or ash sway. 1 is the usual way, which also counts without this value. | 0 to 10 | `sway` |
| Glow | How much of the ash glows. 1 is about every third flake. Without it, none does. | 0 to 1 | `glow` |
| Color | The name of the color of what falls. Without it, it has the usual one of its kind. | A color of the effect | `color` |
| Wetness | How wet the world gets, from 0 for dry to 1 for soaked with puddles. Without it, enough rain soaks it. Only rain and melting snow make it wet. | 0 to 1 | `wetness` |
| Puddles | How much of flat ground puddles fill in a soaked world. Without it, this is 0.4. | 0 to 1 | `puddles` |
| Cover | How white the world gets, from 0 for not at all to 1 for snow on everything that faces up. Without it, enough snow covers it. Hail covers less. | 0 to 1 | `cover` |
| Color on the ground | The name of the color of what lies on the ground. Without it, it is white as snow. Ash needs a gray. | A color of the effect | `coverColor` |
| Changes within | How many seconds it takes at most until the world is as wet or as white as it gets. Without it, this is 30. | 0.1 to 3600 | `secondsToChange` |
| Ends within | How many seconds a soaked or white world takes until it is dry again, or until all has melted. Without it, this is 120. | 0.1 to 36000 | `secondsToEnd` |
| Clouds | How much of the sky clouds cover at least. They are gray, and so is the light. Without it, the sky keeps its clouds. A game can leave out all changes of the sky. | 0 to 1 | `clouds` |
| Darkness | How much darker the sky, the clouds and the light get. 0.3 is a gray day, and 0.8 the dark before a thunderstorm. Without it, they stay as bright. | 0 to 1 | `darkness` |
| Haze | How much of what is far away hides behind all the drops or flakes. 1 hides all of it. In a flat view, it is fog in front of the game and behind it. Without it, the haze stays as it is. | 0 to 1 | `haze` |
| Color of the haze | The name of the color of that haze. Without it, it has that of the horizon. | A color of the effect | `hazeColor` |
| Haze: begins after | How far from the viewer that haze begins, in units. Without it, it begins at once. | 0 to 10000 | `hazeStart` |
| Haze: half hidden | After how many more units that haze hides half of what it can hide. Without it, this is 40. | 0.1 to 10000 | `hazeHalf` |
| Strikes a minute | About how often lightning strikes in one minute. The "Parts" of the file are then one strike. Its light is also inside of the clouds. Without it, there is none. | 0 to 20 | `lightning` |
| Color of lightning | The name of the color of the light of lightning in the clouds. Without it, it is a bluish white. | A color of the effect | `lightningColor` |
| Light of lightning | How bright lightning lights the clouds and the world. Without it, this is 1. | 0 to 3 | `lightningLight` |
| Nearest strike | How far from the viewer the nearest lightning strikes, in units. Without it, this is 90. | 1 to 10000 | `lightningNear` |
| Farthest strike | How far from the viewer the farthest lightning strikes, in units. The farther, the later one hears the thunder. Without it, this is 500. | 1 to 10000 | `lightningFar` |
| Sound of thunder | The sound of thunder: a WAV file, or the file of an effect that is only heard, such as effects/sounds/near-thunder.json. The effect wishes for it as long after the light as the sound needs, and the game plays it. When the weather is copied into a game, its thunder is copied too. | A sound of the library | `thunder` |
| Fog fades above | How high fog reaches above the ground, in units. Only a flat view uses it. Without it, "Haze" is everywhere, and "Fog" reaches 2.5 units. | 0.05 to 1000 | `fogHeight` |
| Lumps of fog | How large the lumps of the fog are, in units. Only a flat view uses it. Without it, this is 3. | 0.1 to 1000 | `fogSize` |
| Depth of snow | How high snow, hail or ash lies on ledges in the end, in units. Only a flat view uses it. Without it, this is 0.25. | 0 to 100 | `coverDepth` |

### Slime

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Color | The name of the color of the slime. | A color of the effect | `color` |
| Edge color | The name of the color of its edge. Without it, this is a dark green. | A color of the effect | `edgeColor` |
| Color of the light | The name of the color of the light on it, and of its hottest places when it has "Fire". Without it, this is a pale green. | A color of the effect | `shineColor` |
| How many drops | Of how many drops the puddle is made. They flow into each other, so more of them make it fuller. | 1 to 32, whole | `drops` |
| Size of drops | How large the drops are from the middle to the edge, in units. | 0.02 to 100 | `dropSize` |
| Width | How wide the puddle is, in units. | 0.1 to 1000 | `width` |
| Lumps rise | How high lumps rise out of the puddle, in units. When they rise high enough, they come off for a moment. Without it, this is 0.6. | 0 to 100 | `rise` |
| Drips after | After about how many seconds the next drop falls, when the game gives the slime a ceiling. Without it, none falls. | 0.5 to 600 | `dripSeconds` |
| See through | How well one sees through it. 0 is not at all, and 1 leaves only its edge and its light. Without it, this is 0.2. | 0 to 1 | `clearness` |
| Glowing edge | How wide its edge is, in units. In pixel art, this is at least one pixel. Without it, this is 0.06. | 0 to 10 | `edgeWidth` |
| Shine | How strong the light on it is. Without it, this is 0.8. | 0 to 1 | `shine` |
| Fire | How much of it glows, as lava does. Without it, none does. | 0 to 1 | `heat` |
| Brightness | How bright the glowing places are. More than 1 needs the bright light of a game. Without it, this is 1. | 0 to 20 | `brightness` |
| Halo | How strong the soft light around the glowing places is. Without it, there is none. | 0 to 1 | `halo` |

### Jelly

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Softness | How far it gives way when it lands, is pushed or is hit. 1 is like jelly, 0.3 like rubber, and 0 is stiff. | 0 to 3 | `softness` |
| Wobbles a second | How often it wobbles to and fro in one second. Large things wobble slowly. Without it, this is 2.6. | 0.2 to 12 | `wobblesPerSecond` |
| Half as far after | After how many seconds it wobbles only half as far. Without it, this is 0.35. | 0.05 to 10 | `halfSeconds` |
| Color | The name of a color that is multiplied with the picture, so a white picture gets this color. Without it, the picture stays as it is. | A color of the effect | `color` |

### Marks

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Shape | What leaves the marks: a "Foot", a "Wheel", or something "Round" that rolls or goes through. | Foot, Wheel, Round | `shape` |
| Width of marks | How wide a mark is, in units. A shoe has about 0.12 and is 2.6 times as long, a wheel of a car has 0.2, and somebody who walks opens fog for about 1.6. | 0.01 to 10 | `width` |
| Depth of marks | How deep a mark is in the ground or in the snow, in units. Without it, this is 0.05. | 0 to 2 | `depth` |
| Raised beside them | How high the ground rises beside a mark, as a part of "Depth". Snow has about 0.2, dry sand 0.4 and mud 0.6. Without it, this is 0.35. | 0 to 1 | `edge` |
| Grass lies flat | How flat the grass lies. 1 is on the ground, which also counts without this value. | 0 to 1 | `flatness` |
| Marks stay for | After how many seconds a mark is full again, the grass stands again or the fog is closed. Without it, marks stay, and fog needs 6. | 0.1 to 36000 | `seconds` |

### Sound

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Kind | What is heard. These go on until the game stops them: "Rain", "Wind", "Stream", "Waves", "How many drops" that fall into water, "Fire", the "Buzz" of an insect, and a "Motor". These play once: "Sound of thunder", "Blast", "Rocket", "Step", "Hit", "Swing", "Magic" and "Reward". | Rain, Wind, Stream, Waves, Drops, Fire, Buzz, Motor, Thunder, Blast, Rocket, Step, Hit, Swing, Magic, Reward | `kind` |
| Ground | What rain falls on, a foot steps on, something hits, or wind blows through. Rain has leaves, grass, stone, wood, metal, cloth and water, and without this value it falls on earth. A step has grass, leaves, stone, wood, gravel, sand, mud, snow, metal and water, and a hit has these, cloth and glass. Both need it. Wind has leaves and grass, and without this value it is only air. | Leaves, Grass, Stone, Wood, Metal, Cloth, Water, Gravel, Sand, Mud, Snow, Glass | `ground` |
| Loudness | How loud it is, from 0 for silent to 1, which also counts without this value. It changes nothing else. | 0 to 1 | `volume` |
| How much sound | How much of it there is: from single drops to a roar, from a light breeze to a storm, from embers to a blaze, or how hard something hits. 0 is hardly anything, and 1 the most. It changes how it sounds, not only how loud it is, and a game can change it while it plays. Without it, this is 0.6. | 0 to 1 | `strength` |
| Sounds as large as | How large or heavy that is what makes the sound: the drops, the waves, the fire, the person or the thing. Larger things sound deeper. Without it, this is 1, which is the usual size. | 0.1 to 10 | `size` |
| Time of the sound | How long it takes, in seconds: the whole sound for one that plays once, and from one wave to the next for "Waves". Without it, each kind has its usual time. | 0.05 to 60 | `seconds` |
| Sounds as far as | How far away it happens, in meters. Far away, high tones are lost, and thunder and blasts get longer and softer. Without it, thunder is 1000 away, and a blast and a rocket 30. | 1 to 20000 | `distance` |
| Small sounds | About how many single small sounds there are in one second at full "Strength": drops, bubbles, crackles, crumbs under a foot, splinters or sparkles. Without it, each kind has its usual number. | 0 to 2000 | `grains` |
| Even rushing | How much even rushing there is behind the single sounds, such as many drops far away, the hiss of a fire, the tires of a car or the air in a spell. 0 is none. Without it, this is 0.5. | 0 to 1 | `rush` |
| Lowest tones | Tones that are lower than this get softer, in hertz. Take 200 or more for something thin, such as a small radio. Without it, all low tones stay. | 20 to 20000 | `low` |
| Highest tones | Tones that are higher than this get softer, in hertz. 1000 sounds dull, as from another room. Without it, all high tones stay. | 20 to 20000 | `high` |
| Clear tone | How clearly one hears a single tone in it: the howl of wind, the whistle of a rocket or a blade, how sharp a buzz is, how clearly a motor beats, or how long a thing rings. 0 is none, and 1 the most. Without it, each kind has its usual amount. | 0 to 1 | `tone` |
| Height of the tone | How high that tone is, in hertz. 440 is the A in the middle of a piano, and twice as much is an octave higher. For "Rocket", "Magic" and "Reward", it is where the sound begins. For "Buzz", it is how often the wings beat, and for "Motor" how often it fires. Without it, each kind has its usual height. | 20 to 8000 | `pitch` |
| Tone rises | By how much the tone rises until the end, in half tones. 12 is an octave, and less than 0 lets it fall. Without it, a rocket rises by 14, and a swing and a spell do not. | -48 to 48 | `rise` |
| Notes | The notes one after another, in half tones above "Pitch", such as \[0, 4, 7, 12]. A reward plays them as a tune, and a spell lets them flow into each other. It can have up to 16. | Notes, only in the file | `notes` |
| Sound comes, goes | How much it gets stronger and weaker by itself, as in gusts of wind. 0 is always the same, and 1 lets it almost stop now and then. Without it, each kind has its usual amount. | 0 to 1 | `gusts` |
| Left to right | How wide it is. 0 comes from one point, and 1 from everywhere between left and right. Without it, each kind has its usual width. | 0 to 1 | `width` |
| Different each time | How different it is each time it plays. 0 is almost the same, and 1 very different. Without it, this is 0.5. | 0 to 1 | `variety` |

### Room

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Width of the room | How wide and high the room is, in meters. A small room has 3, a church 20. | 1 to 100 | `size` |
| Hardness of walls | How hard its walls are, from 0 for curtains and leaves to 1 for polished stone. Hard walls echo longer and brighter. | 0 to 1 | `hardness` |
| Loudness of echo | How loud its echo is, from 0 for none to 1 for about as loud as the sound itself. | 0 to 1 | `strength` |
| Length of the room | How long the room is, in meters. A corridor is much longer than wide. Without it, the room is as long as it is wide. | 1 to 200 | `length` |

### Filter

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Kind | What is between the sound and the listener: a "Wall", "Water", an old "Radio" or a "Telephone". The other values change it. | Wall, Water, Radio, Telephone | `kind` |
| How much filter | How much of it there is, from 0 for nothing to 1 for all of it, which also counts without this value. A thin wall has less. | 0 to 1 | `strength` |
| Lowest tones left | The deepest tone that stays, in hertz. Without it, each kind has its usual one, and a wall lets all deep tones through. | 10 to 20000 | `low` |
| Highest tones left | The highest tone that stays, in hertz. Without it, a wall has 420, water 320, a radio 3800 and a telephone 2600. | 10 to 20000 | `high` |
| Scratching | How much it scratches, as a loudspeaker that is too loud, from 0 for clean to 1. Without it, only a radio and a telephone do. | 0 to 1 | `grit` |
| Loudness after it | How loud what is left is, from 0 for silent to 1. Without it, each kind has its usual one. | 0 to 1 | `volume` |

### Movement

| Value | What it does | What it can be | In the file |
|---|---|---|---|
| Kind | How it moves: "Still" stays ahead of the listener, "Pass" goes by from left to right again and again, "Circle" goes around the listener, and "Wander" flies here and there. | Still, Pass, Circle, Wander | `kind` |
| How far away | How far away it is, in meters: how far ahead for "Still", how close it comes for "Pass", and how large the circle or the place is where it wanders. | 0.1 to 20000 | `distance` |
| How fast it moves | How fast it is, in meters each second. A car in a town has 14. Every kind except "Still" needs it. | 0.1 to 200 | `speed` |
| Heard as far as | How far away it is still heard, in meters. It has to be more than "Distance". | 0.5 to 50000 | `reach` |

***

❰ [Back to the manual](README.md)
