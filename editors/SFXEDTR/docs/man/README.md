<div align="center">

  <img src="../../img/SFXEDTR-Cartridge.png" alt="SFXEDTR" width="346">

</div>

SFXEDTR is an editor for special effects. You open the library, find an effect, change it while it plays, and save it or copy it into a game. You can also build one from nothing.

The library has 321 effects, and 77 of them are only [heard](#sounds). The others are fire, smoke, explosions and fireworks, swings, shots and hits, numbers that pop up, marks on the ground, warning areas, lamps, street lamps and torches, dust and sparks, moods for a whole picture, skies, wind and grass, rain and snow, footprints and tracks, slime and jelly, light that dazzles, soft backgrounds, hot air and shock waves, magic from beams and lightning to shields and portals, things that break and dissolve, old screens, changes from one scene to the next, and rewards and signs, such as coins, confetti, a countdown and a shine on a card, and water: lakes, rivers, the sea and splashes, and materials: metal, glass, wood, stone, lava and ground.

## Start the editor

1. Download [SFXEDTR.zip](../../release/SFXEDTR.zip) and unpack it.
2. Start `SFXEDTR.exe`. Nothing has to be installed.

It needs 64-bit Windows 10 or newer and a graphics card with Direct3D 12. The program is not signed, so Windows can [warn you or block it](../../../../docs/man/Exporting.md#what-players-see-on-windows). There is no download for Macs yet. On a Mac, start it from the engine's source instead: double-click `start/MacOS/SFXEDTR.command` in the engine's folder, which needs the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0).

**The first start of SFXEDTR on a Mac.** A clone made with [GitHub Desktop](https://desktop.github.com) has no problem, so get the engine that way if you can. Files that came as a ZIP from a browser are marked, and macOS says "Apple could not verify" that they are free of malware and does not open them. Then:

1. Double-click the file once, and close the message with **Done**.
2. Open **System Settings**, then **Privacy & Security**, scroll down to **Security** and click **Open Anyway**. The button is there for about an hour after the try.
3. Confirm, with your password if it asks. From then on the file opens with a double-click.

[Apple explains it here](https://support.apple.com/en-us/102445). Do this only for files that you trust, and never turn off the protection as a whole.

The download is version 26.12.8.29 and has everything that this manual describes. To build from the source, double-click `start/Windows/SFXEDTR.cmd` in the engine's folder, or `start/MacOS/SFXEDTR.command` on a Mac. That needs the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0).

**To change the library of the engine itself,** start the editor from the folder of the repository. It then saves into the library:

```powershell
dotnet run --project editors/SFXEDTR/src
```

## Find an effect

The page **Library** shows a card for each group of effects. Rest the mouse on a card to see it play.

<img src="../../img/Library.png" alt="The library, with a card for each group of effects" width="720">

- **Search** knows everyday words, such as `boom` or `rocket`.
- **Themes** on the left show one kind, such as hits.
- **Show only** leaves out what you do not need: flat games or games with depth, an art style, or the effects that one of your games has a copy of.
- **Favorites** has the effects that you marked, and **My own** those that you saved as new ones.

Click a card to open it. A group has several versions, such as an earthquake, a heavy hit and a small hit. They are in a list on the left of the next page.

## Change an effect

The page **Effect** shows it large in the middle, with its controls on the right.

<img src="../../img/Effect.png" alt="A big blast at night, with its sliders on the right" width="720">

| Control | What it does |
|---|---|
| Size, Speed, Strength | Change the whole effect. 1 is as it was made |
| Colors | Each color has a name. A change is seen everywhere that color is used |
| This effect | Up to four controls that fit this effect, such as Dust or Flicker |
| Set up this page | Makes and changes the controls and the names of the colors. See [below](#make-your-own-simple-controls) |

Beside **Simple** are two more pages: **[Parts](#build-with-parts)** has everything the effect is made of, and **[Variations](#nine-variations)** shows nine others like it. You can switch at any time. Nothing gets lost.

Below the effect you can play it again, pause it, let it repeat and see it in slow motion. A number for chance decides how the pieces fly, and the same number always looks the same. **New chance** takes another one, as a game does each time.

There you also choose how you see it. This changes nothing in the file:

- **Style** shows the effect as a realistic, a cartoon or a pixel art game draws it. When you see another style than the one it was made for, the numbers that you change under **Parts** count only in that style.
- **Redraw** shows it with more or fewer pictures in one second. Pixel art has 12 and cartoons 15, as if somebody had drawn each one. **Smooth** moves in every picture. A game can choose its own number, as [the guide](../../../../docs/man/AI-Guide.md#how-often-an-effect-moves) shows.
- **Backdrop** puts it in front of something dark or bright, a garden in pixel art, or things with depth: a floor, a dark workshop, a meadow with a low sun, a toy world, a figure seen from near by, a street at night, a small stage with three colored lights, a clearing in the woods at night, and a training yard. A chimney has its house below it, and a torch its post. Each effect offers only those on which one can see it, so hot air has no plain wall. In the street and on the stage, the lamps of an effect light everything around them.
- **Moves** lets the effect go there and back, in an arc or around, as a thing that flies. A blue handle in the view sets the second point.
- **Post of** and **Freeze, shake** are there in the [training yard](#swings-shots-and-hits).
- **Calm** shows what players see who turned on calm effects: less shaking and flashing, no flicker, no zoom, and nothing in black and white.
- **Sound** turns the sounds of the effects on or off.

The line at the bottom of the picture says how many particles there are at most, and how much of the view they paint. An effect that paints the view many times over can make a game slow.

**See saved** jumps between the saved version and yours. **Undo** takes back every change, one after the other, also after saving.

## Make a new effect

The shortest way to a simple effect:

1. In the library, press **New effect** and give it a name.
2. Leave **Begin with** at **A part that is ready**, choose a kind and a part, such as **Smoke and fire** and **Ball of fire**, and press **Make it**. It plays at once.
3. Press **Add a part** on the left and add **Sparks**. Do it again for a sound or light.
4. Choose a part in the list and change its numbers on the right. Dragging the name of a number is the fastest way.
5. Press **Save**.

An effect can also begin with nothing, or with a copy of any effect of the library. Nothing is written into a file until you save it. Until then, the effect is in the library under **Not saved yet**. An effect without parts cannot be saved.

## Build with parts

The page **Parts** shows what an effect is made of. The list on the left has all parts in the order in which they start, with the second at which each one begins. The numbers on the right belong to the chosen part.

<img src="../../img/Parts.png" alt="The parts of a big blast, and the numbers of its fireball" width="720">

| Button | What it does |
|---|---|
| Copy part, Delete | Doubles or removes the chosen part. A deleted part also leaves the simple controls, and what followed it stays where it was in time |
| Up, Down | Change the order of parts that start at the same moment. The later one is drawn on top |
| Off | Leaves the part out, also in a game, until you turn it on again |
| Show alone | Shows only this part, with what it needs. This is not saved |
| Add a part | Offers parts that look good already, in thirteen kinds, and every part of the other effects |

- **The numbers that matter most come first.** **Show everything** has the rest. Rest the mouse on a name to read what it does.
- **Drag a name to the side** to change its number, or type into the field.
- **Click a name** to open it. A number can be always the same, or by chance between two. It can also change over time, with a curve that you choose or [draw](#draw-a-curve). The small picture beside the name shows this.
- **Begins** lets a part start with the effect, or after another part begins or ends. When you make the flash longer, the smoke then waits for it.
- **Colors have names.** Everything with the same name changes together. **A new color** gives a part its own.

### Move parts in time

The timeline below the view has a bar for each part, from its beginning to its end. Drag its upper edge to make it higher.

<img src="../../img/Timeline.png" alt="The timeline of a campfire after its end, with the curve of its flames beside it" width="720">

- **Drag a bar** to move its beginning. What waits for this part moves along. Bars catch where another one begins or ends.
- **Drag the end of a bar** to change how long the part goes on. When a bar has two shades, new things come in the bright part, and the last ones fade in the dark part. Both ends can be dragged. A pale beginning means that chance decides when it starts.
- **Drag along the numbers on top** to move through the time, also backward. The effect stops there. **Play** goes on from the beginning.
- **End it** is there for effects that go on until a game ends them, such as a campfire. It shows how the effect goes out. The time waits at the blue line until then.

Some bars cannot be moved, such as a band that follows something else. Rest the mouse on a bar to read why. A sound is only a short mark, because the timeline does not know how long it is.

### Draw a curve

1. Click the name of a number, such as **Size**. Not every number can change over time.
2. Under **Over time**, choose a curve, or **Draw a new one** for a straight line.
3. Click into the large picture to add a point, and drag a point to move it. **Remove it** takes the chosen one away.

The beginning is on the left and the end on the right. The number is multiplied by the height of the curve, so the thin line at 1 is the number itself. **When** and **Times** take exact values for the chosen point. What you draw belongs only to this number, and the curves of the list stay as they are.

## Make your own simple controls

Press **Set up this page** on the page **Simple**. An effect has up to four controls of its own.

1. Under **New control for**, choose a number. Then give the control a name and a sentence.
2. Under **Also changes**, choose more numbers that it changes.
3. Set how far it goes. 1 is always the effect as its parts say, and 2 is twice as much.

You can do the same from the other side: open a number under **Parts** and choose its control. The names of the colors, what the effect is, how high it is, where a game puts it and [which weapon it is shown with](#swings-shots-and-hits) are on the same page.

## Nine variations

The page **Variations** changes some numbers by chance and shows nine results at once.

<img src="../../img/Variations.png" alt="Nine variations of a big blast" width="720">

- **Click one** to go on with it. The next nine come from there. **Undo** brings back what you had.
- **Nine others** makes new ones, and **The nine before** goes back.
- **How much** decides whether they are nearly the same or very different.
- **Numbers, Times and Colors** can each be left alone.
- **Leave as it is** keeps a whole part or a color. To keep a single number, open it under **Parts**.

Names and what a control does never change.

## Fire, smoke and blasts

| Group | Effects | What changes them the most |
|---|---|---|
| Fire | Candle, campfire, torch, burning house | **Flames** or **Fire**, **Smoke**, and **Light** or **Sparks** |
| Smoke | Chimney smoke, steam, dust cloud | **Amount** or **Thickness**, **Height** or **Pressure**, and **Wind** or **Spread** |
| Embers and ash | Rising embers, falling ash | **Amount**, **Speed** and **Glow** |
| Explosions | Small pop, big blast, magic burst, plasma blast, poison cloud | **Size** at the top, **Fireball** or **Force**, and **Smoke** or **Light** |
| Fireworks | Golden willow, colored ball, crackling stars, finale | **Width** or **Size**, **Stars** or **Rockets**, and **Length** or **Time** |

- **Look at them in all three styles.** The realistic ones are soft. A cartoon has hard edges and few colors, and pixel art has whole pixels.
- **Slow motion** shows how a blast is made: first the flash, then the fireball, the ring and the stones, then embers, and smoke at last.
- **Nothing flashes more than three times in one second,** also in the finale. **Calm** makes the flashes softer.
- **When too much happens at once,** a game leaves out smoke and lamps first, so that every hit is still seen.

## Swings, shots and hits

Most of these effects are shown in the **training yard**. A figure hits a post with the weapon that fits the effect, again and again.

<img src="../../img/Training.png" alt="A figure hits a wooden post with a heavy axe, and splinters fly" width="720">

- **Post of** changes what the post is made of: wood, stone, metal, earth or water. Something else flies off each time, with another sound.
- **Freeze, shake** turns off everything that makes a hit strong. Play a hit with it and without it to see how much it does.
- **Vibration** lets a connected gamepad vibrate with the strong hits. **Slow motor** and **Quick motor** in **Shake, freeze and flash** set how strongly.
- **The sparks are effects of their own,** in the group Hit sparks. When you save a change to them, every weapon in the yard uses it.

| Group | Effects | What changes them the most |
|---|---|---|
| Swings | Sword, heavy axe, double cut, claws, whip | **Length** and **Width** |
| Hit sparks | Metal, stone, wood, earth, water | **Freeze**, **Shaking**, and how much flies off |
| Digging | Soil from a shovel, running mound, burst from the ground | **Amount** or **Clods**, and **Height** or **Force** |
| Hit on a figure | White flash, outline, outline through walls, copies behind a dash | **Strength**, and the color |
| Heavy hit | Freeze and zoom, ground slam | **Freeze** and **Shaking** |
| Comic hit | Black and white moment, speed lines | **Time** and **Freeze** |
| Shots | Pistol, shotgun, cannon, flying shell, and where it hits | **Flash**, **Smoke** and **Shaking** |
| Bullets | Ricochet, bright trail | **Length** and **Speed** |
| Warning areas | Circle, slice, strip | **Size** and **Time** |
| Marks | Scorch mark, crack, bullet hole | **Size** |
| Numbers and words | Damage, critical hit, healing, miss | **Size** and **Height** |

**Why a hit feels strong:** it is a small sequence. First comes the contact, with sparks and a sound. Then everything stands still for a few hundredths of a second, and only the sparks move. Then come the shake and the recoil. **Slow motion** shows it. A little more **Freeze** often does more than a lot more **Shaking**.

- **Numbers and words** are only examples here. In a game, the code says what they show.
- **A warning area** fills up until the hit comes. It has a bright edge and a moving front, so that nobody has to tell colors apart.
- **Marks** stay on the ground or the wall for a while. In a flat game, they are a picture that lies there.
- **For your own effect,** choose under **Set up this page** at **Shown with** which weapon the figure uses.

## Magic

Beams, lightning, missiles and shields are shown with **two figures** who stand opposite each other. One casts, and the other is hit.

<img src="../../img/Magic.png" alt="A shield of six-sided cells ripples where it was hit, and the patterns to choose from are on the right" width="720">

- **Click on a shield** to hit it, as often and at as many places as you like. The other figure throws something at it again and again, too.
- **Ring of stones** is a backdrop at dusk, on which magic can be seen well. Everything else works there too.

| Group | Effects | What changes them the most |
|---|---|---|
| Beams | Steady, charged, draining | **Width** and **Shine** |
| Lightning | Forked bolt, electric arc, chain lightning, far flicker | **Width**, **Ragged** and **Forks** |
| Shields | Bubble, honeycomb, wall, breaking | **Size**, **Cells** or **Pattern**, and **Filling** |
| Portals | Ring, on the ground, tear in the air | **Size** or **Width**, and **Whirl** |
| Magic circles | Simple, large and turning, warning | **Size**, **Points** and **Turning** |
| Charging up | Small, large, released | **Size** and **Force** |
| Healing and strength | Healing light, aura, stronger, weaker | **Size** or **Width**, and **Shine** |
| Conditions | Burning, frozen, poisoned, cursed, stunned, asleep, turned to stone | The first control of each, such as **Ice** or **Flames** |
| Ice | Creeping frost, crystals from the ground, cold breath | **Size**, **Number** and **Force** |
| Black hole | Black hole, implosion | **Size** and **Bending** |
| Flying magic | Magic missile, fireball, comet, meteor, rain of arrows | **Size** and **Tail** |

- **Each condition has a sign,** such as crystals at the feet or stars around the head. So nobody has to tell colors apart, and a figure can have two at once.
- **Lightning is the same again** until you press **New chance**.
- **A black hole bends what is behind it.** Look at it in front of something with details, and not in the dark.

### Choose a pattern

Many of these effects have a painted pattern, such as honeycomb, cracks or runes. Under **Parts**, click the small picture beside **Pattern** to see all 26, and click one to take it.

- **Second pattern** and **Mixed** put two together: both at once, either of them, one without the other, or one that bends the other.
- **Seen where** says which part is painted, such as a ring or only the edge.
- **How fine** says how small the pattern is.
- **Flow right**, **Flow up**, **Stretch** and **Swinging** move it.
- **Grows for** says how many seconds it takes to grow, and **Grows how** in what order: in spots, outward, upward, piece by piece, or around like the hand of a clock.
- **On a ball** and **On a wall** lay it on a ball, or let it stand like a wall.

## Break and dissolve

What breaks is shown with a **row of bricks**. A glowing ball hits the brick that fits the effect first, and then the others.

<img src="../../img/Breaking.png" alt="A glowing ball has hit a brick of glass, which flies apart into long splinters between bricks of clay, metal and earth" width="720">

- **The bricks break in 3D and in 2D.** Choose another **Backdrop** to see both. In 3D the pieces are solid, and in 2D they are pieces of the picture.
- **Each brick uses the effect of its own material.** When you save a change to **Breaking clay**, the clay brick breaks that way with the other three effects too.
- **Slow motion** shows that all pieces together are the whole brick at first.
- **What is hidden is shown at night,** because by day everything would be seen. The lamp moves by itself.

| Group | Effects | What changes them the most |
|---|---|---|
| Shattering | Glass, clay, metal, earth | **Force**, and **Splinters**, **Pieces**, **Plates** or **Crumbs** |
| Dissolving | Burning away, blown to dust, melting into light, appearing | **Time** and **Glowing edge**, or **Grains** for dust |
| Teleport and hologram | Teleport, hologram, lost signal | **Light**, **Clearness** and **Strength** |
| Hidden things | Seen in lamplight, scanner, invisible shimmer | **Glowing edge**, **Line** and **Time** |

**What a thing breaks like** is on the page **Parts** at **Breaks like**. There you can also choose the pattern through which something dissolves, and where it begins.

## Change the whole picture

These effects change everything that is seen. Three texts of a game are in front of them, so that you see whether they stay easy to read. **Texts change too** on the page **Every number** lets the look cover them as well.

| Group | Effects | What changes them the most | Fits best |
|---|---|---|---|
| Old screens | Old TV | **Curve** and **Lines** | Pixel art |
| Old screens | Bad signal | **Strength** and **Slipping** | Realistic, cartoon |
| Old screens | Old film | **Strength** and **Scratches** | Realistic |
| Views | Color fringes, night vision, fisheye | **Strength** or **Brightness** | Realistic |
| Views | Danger at the edges | **Strength** and **Reach** | Realistic, cartoon |
| Views | Big pixels | **Rows** | Pixel art |
| On the lens | Rain, frost | **Strength** or **Reach** | Realistic |

- **A game can use several at once.** They always go in the same order, from the lens to the screen, so that rain never lies on top of the lines of a TV.
- **Calm** makes the bad signal and the color fringes much weaker, and stops the unrest of the old film and the beat of the danger.

## Change from one scene to the next

There are nine changes: closing circle, wipe, through big pixels, melting picture, blinds, slash through the picture, burning picture, shattering picture and TV off.

- **From** and **Backdrop** below the view say between which two pictures it goes. One can be a menu. It goes there and back again.
- **Drag "How far"** to stop it anywhere. Take off **Pause** to let it go on.
- **Time** changes it the most, and then **Border**. **Direction** turns a wipe, blinds and a slash.
- **Its sound** is on the page **Every number**.
- **For which style:** the closing circle, blinds and the slash fit a cartoon. Big pixels, melting and TV off fit pixel art. The others fit a realistic game.

## Rewards and signs

The groups Picking up, Celebration, Combo and countdown, Treasure and Shine are for a game that wants to say "well done" or "look here". They are shown in a small shop: something on a table is picked up and flies to where coins are counted, a chest opens, or a shine runs over one of three cards. In a game, the effect needs to know [where the counter is](../../../../docs/man/AI-Guide.md#rewards-and-signs).

The shine and the soft pulsing are for 2D. A bar that follows late, such as for health, is no effect, and [the guide](../../../../docs/man/AI-Guide.md#rewards-and-signs) shows how a game draws it.

## Skies

Skies from noon to midnight, fog and beams of light. They are in the theme **Weather and sky**, on the cards **Sky by day**, **Sky at night**, and **Fog and sunbeams**. The card **Sky and haze** has two plain ones.

<img src="../../img/Sky.png" alt="A red evening sky over a mountain lake, with the controls for the time of day, the clouds and the haze on the right" width="720">

- **Time of day** goes from midnight to midnight and changes everything at once: the sky, the light, the shadows and the haze. 1 is the time that the effect was made with.
- **Play** begins the day again. Changing a number does not, so that you can stop at a moment with **Pause** and change it there.
- **Hold the mouse button and drag** to look from another side.
- **Backdrop** puts any sky above another place. There are two new ones, a clearing in a wood and an old room with a window. Most skies are shown above the lake first, and the sunset at sea.

<img src="../../img/Skies.png" alt="A clear noon, a sunset at sea, a rainbow, northern lights, morning mist and beams of light in a wood" width="720">

| Effect | What changes it the most |
|---|---|
| Clear noon, gray day | **Time of day** and **Clouds** |
| Sunset | **Time of day** and **Glow** |
| Rainbow after the rain | **Height of the sun**, because the bow stands opposite it |
| Whole day in a minute | **Length of a day** and **Clouds** |
| Starry night | **Stars** and **Milky Way** |
| Northern lights | **Strength** |
| Shooting stars | **How many** |
| Morning mist | **Fog** and **Banks** |
| Beams through the trees, dusty room | **Beams** and **Height of the sun** |

- **Beams need something that throws a shadow,** such as trees or a wall with a window. Above the lake they are only a haze.
- **The rainbow, the wood and the room have colors of their own** and no time of day. Their page **Every number** has all colors.
- **Speed** changes how fast the time, the clouds and the fog go, and **Strength** how much haze, fog and beams there are.
- **Calm** lets stars twinkle less and makes shooting stars weaker.
- **Styles change nothing.** Skies always look realistic.

## Wind and grass

Five winds, from a breeze to a sandstorm, are on the card **Wind** in the theme **Weather and sky**, and a green meadow and dry grass on the card **Grass** in **Nature and ground**. All are shown on a meadow with trees, bushes, a flag and a ball, and the sandstorm on a dry plain.

<img src="../../img/Meadow.png" alt="A meadow in the wind with trees, a flag and a ball in high grass, and the controls of the gusts on the right" width="720">

- **Drag the ball** to roll it through the grass, which bends away and stays down behind it for a while. Let it go, and it rolls on. With the keyboard, confirm the view, and the ball gets a push.
- **Hold the mouse button beside the ball and drag** to look from another side.
- **Changing a number does not begin the gusts again,** and Play does. Play also puts the ball back.

<img src="../../img/Wind.png" alt="A light breeze, gusts, a storm with dark clouds, a whirlwind with leaves, a sandstorm, and dry grass" width="720">

| Effect | What changes it the most |
|---|---|
| Light breeze, gusts, storm | **Strength**, and then **Gusts** |
| Whirlwind | **Dust** and **Width at the top** |
| Sandstorm | **View** and **Sand in the air** |
| Meadow, dry grass | **Length**, and then **Dry blades** or **Pale blades** |

- **The sky belongs to the place.** It gets dark in a strong wind and takes the color of the sand. In a game, you choose the sky yourself.
- **A wind has no parts,** except for the sandstorm. The page **Every number** has the wind below its parts.
- **An effect that flies with the wind,** such as smoke, can be shown on the meadow only when it is made for it. The whirlwind is.
- **Styles change nothing.** Wind and grass always look realistic.

## Rain and snow

Seven kinds of weather are on the card **Rain and snow** in the theme **Weather and sky**. Rain, hail and ash are shown on the street, snow on the meadow, and the thunderstorm at the lake. Each place has a shelter, and under it stays dry. You can choose the other two places below the view.

<img src="../../img/Rain.png" alt="A downpour on a street in the evening, with windows mirrored in the wet paving, and its four controls on the right" width="720">

- **Move Wet world or White world** to go from a dry to a wet street, or from a green to a white meadow. The world changes at once with the slider.
- **Play begins with a dry, green world,** which then changes slowly, as in a game.

<img src="../../img/Weather.png" alt="Drizzle, hail and falling ash on a street, soft snow and a blizzard on a meadow, and lightning at a lake" width="720">

| Effect | What changes it the most |
|---|---|
| Drizzle, downpour, thunderstorm | **Wet world**, and then **Rain** |
| Hail | **White ground**, and then **Size** |
| Soft snow, blizzard | **White world**, and then **Snow** |
| Falling ash | **Gray world** and **Glow** |

- **The street has the light of an evening** for these effects, because one sees no rain at night.
- **You hear the rain, the wind and the thunder.** More rain is louder and has more drops, and thunder comes a moment after its light. The switch **Sound** turns it off.
- **The switch Calm** makes the light of the lightning weak.
- **Styles change nothing.** This weather always looks realistic. [Weather in 2D](#water-weather-slime-and-jelly-in-2d) has all three styles.

## Footprints and tracks

The ground remembers what went over it. Four effects are on the card **Footprints and tracks** in the theme **Nature and ground**: footprints in snow and in sand, wheel marks in mud, and trampled grass. The fifth, fog that parts, is on the card **Fog and sunbeams** in **Weather and sky**.

<img src="../../img/Footprints.png" alt="A figure walks in a circle through a snowy field and leaves footprints, and more prints were drawn with the mouse" width="720">

- **Drag over the ground** to draw a trail of your own. In mud it is the track of a wheel, in grass a trodden path, and in fog an opening.
- **Drag in the sky or far away** to look from another side. On the meadow and the snowy field, the ball can be rolled too.
- **A figure walks in a circle,** and in mud a small car drives a loop. The marks of their first round are there from the beginning.
- **Play begins again** on fresh ground, without any marks. A slider keeps the trail and presses it again with the new number.

<img src="../../img/Marks.png" alt="Footprints in sand, the tracks of a small car in wet mud, a trodden circle in high grass, and fog that has opened behind a figure" width="720">

| Effect | What changes it the most |
|---|---|
| Footprints in snow | **Depth** and **Size**, and **Time** for how soon they are full again |
| Footprints in sand | **Depth** and **Edge** |
| Wheel marks in mud | **Depth**, and then **Wet** |
| Trampled grass | **Path** and **Flatness** |
| Fog that parts | **Opening** and **Time** |

- **Backdrop** has four places for marks: the open ground, the clearing, the meadow and the snowy field. An effect can be shown where its ground, its grass or its fog is.
- **Marks are only seen.** In a game, nothing stumbles over them.
- **Styles change nothing.** Marks always look realistic.

## Water, weather, slime and jelly in 2D

Twelve effects are for flat games. All are shown at one place: a pond in pixel art, with ledges and a cave.

<img src="../../img/Pond.png" alt="Four pictures in pixel art: a figure has jumped into a pond, with a splash and waves, snow lies on ledges, green slime hangs and lies in a cave, and a pink block of jelly is squashed on the grass" width="720">

- **Click on the water,** and the figure runs, jumps in there, and climbs out again. The faster the fall, the higher the splash. While it is on its way, a click throws in a pebble.
- **Click on the slime** to push it away, and **click beside the jelly** to hit it from that side. Without a mouse, go to the view with the Tab key and press Enter.
- **Hold the mouse button and drag** to look around.
- **Styles change a lot here.** **Realistic** is smooth, **Cartoon** has hard edges and few colors, and **Pixel art** keeps to the pixels of the place. Water, snow and slime that are drawn also move in fewer pictures a second.

<img src="../../img/Styles2D.png" alt="The same splash, snow and slime three times: in pixel art, realistic and as a cartoon" width="720">

| Effect | Card | What changes it the most |
|---|---|---|
| Calm pond, stream, waves with splashes, under water | **Seen from the side** in **Water** | **Mirror**, **Current**, **Waves** and **Beams** |
| Drizzle, downpour, soft snow, blizzard | **Rain and snow in 2D** in **Weather and sky** | **Rain** or **Snow**, and **Wind** |
| Ground fog | **Fog in 2D** in **Weather and sky** | **Height** and **Thickness** |
| Green slime, lava slime | **Slime and jelly** in **Nature and ground** | **Lumps** and **Drops**, and **Heat** for lava |
| Wobbling jelly | **Slime and jelly** | **Softness** |

- **Rain falls into the pond** and splashes on every ledge. **Play** begins with clean ledges, and snow gets higher from then on.
- **Jelly is a picture of the game.** The effect only bends it, and gives it a color.
- **[In a game](../../../../docs/man/AI-Guide.md#water-weather-slime-and-jelly-in-2d)**, the game says where the water, the ledges and the slime are.

## Water

Lakes, the sea, rivers and splashes. They are in the theme **Water**.

### Lakes and pools

A mountain lake, a muddy pond, a swimming pool, a puddle, and light that moves over the ground under water. They are on the card **Lake**.

<img src="../../img/Lake.png" alt="A mountain lake with a hut, a pier and pines. A ring runs over the water, and the sun glitters on it" width="720">

- **Click on the water** to make a ring. Rings cross each other and come back from the shore, the rocks and the posts of the pier. Without a mouse, go to the view with the Tab key and press Enter.
- **Hold the mouse button and drag** to look from another side, or from higher and lower. When you let go, the camera goes on from there. By itself it goes around the water, down close to it and up again.
- **Backdrop** puts any of them into the lake, the pool or the yard with puddles, and also onto the sea or into the river.

| Effect | What changes it the most |
|---|---|
| Mountain lake | **Clear** and **Wind**, and the color **Water** |
| Muddy pond | **Mirror** and **Wind** |
| Swimming pool | **Clear** and **Movement** |
| Puddle | **Mirror** and **Mud** |
| Light under water | **Light** and **Net size** |

### The sea and rivers

<img src="../../img/Sea.png" alt="A stormy sea with foam on its waves, a boat, a buoy and balls that float" width="720">

The gentle and the stormy sea have a boat and a buoy. The quiet river and the rapids have rocks, a waterfall and logs that drift down.

- **Click on the water** to drop a ball. It splashes, floats, leans with the waves and drifts away with a river. There can be 12, and then the oldest one falls again. **Play** takes them away.
- **Hold the mouse button and drag** to look from another side.

<img src="../../img/River.png" alt="Rapids with a waterfall, white water behind the rocks, and logs" width="720">

| Effect | What changes it the most |
|---|---|
| Gentle sea | **Wave height** and **Wave length** |
| Stormy sea | **Wave height**, **Steepness** and **Foam** |
| Quiet river | **Flow** and **Clear** |
| Rapids | **Flow** and **Foam** |
| Waterfall | **Speed** and **Mist** |

- **Waves have a limit.** They can be at most a seventh as high as they are long. Real ones break then. When a number is too high, the editor says which one would fit.
- **The waterfall is an effect of parts,** and is shown in the river.

### Splashes

A small and a large one, for something that falls into water. They are shown on the lake, and begin with a ring. In a game, [the game starts the ring](../../../../docs/man/AI-Guide.md#waves-rivers-and-things-that-float). **Height** and **Width** change the small one the most, and **Crown** and **Jet** the large one.

### What counts for all water

- **Size, Speed and Strength** change the ripples, and Speed also how fast a river flows. Strength 0 is water like glass. Large waves have numbers of their own.
- **Glitter** is seen only where the sun is mirrored, so look toward the sun.
- **Calm** makes the glitter and the net of light weaker. Waves stay as high as they are, because things float on them.
- **Water has no parts.** The page **Every number** has all of its numbers. To make a new one, open one and press **Save as a new one**.
- **Styles change nothing.** This water always looks realistic. Water for a flat game has all three styles, and [a place of its own](#water-weather-slime-and-jelly-in-2d).

## Materials

What things are made of: metal, glass, wood, stone, lava, and four kinds of ground. They are in the theme **Materials**.

<img src="../../img/Materials.png" alt="A ball, a block and a bar of polished metal, brushed metal, gold, clear glass, varnished wood, raw wood, wet stone and lava" width="720">

A ball, a block and a bar on a workbench wear the material and turn slowly. **Backdrop** has four places: the bench in the sun, under a lamp and at night, and an open ground. Gravel, grass, paving and soil are shown on the ground first, and glass is never a floor.

<img src="../../img/Ground.png" alt="Gravel, grass, paving and soil from close by to the horizon" width="720">

- **Hold the mouse button and drag** to look from another side.
- **Things mirror the place** where they are, and not each other.

| Effect | What changes it the most |
|---|---|
| Polished metal | **Metal** and **Rough** |
| Gold, brushed metal | **Rough** |
| Scratched metal | **Scratches** |
| Clear and colored glass | **Clear**, and then **Bending** and **Thick** |
| Frosted glass | **Clear** and **Rough** |
| Polished wood | **Grain** and **Varnish** |
| Raw wood, wet stone | **Wet** |
| Dry stone | **Bumps** and **Spots** |
| Gravel | **Contrast** and **Piece size** |
| Grass | **Wet** and **Bumps** |
| Paving, soil | **Wet** and **Piece size** |
| Glowing cracks, lava | **Glow** |

- **Size** changes the size of the pattern, **Strength** how much it is seen, and **Speed** only how fast lava flows.
- **Lava lights nothing by itself.** The bench has a lamp beside it. In a game, the game places one.
- **A material has no parts.** The page **Every number** has all of its numbers, and how wet it is can be set for each. To make a new one, open one and press **Save as a new one**.
- **Styles change nothing.** Materials always look realistic, and there are none in a flat game.

## Sounds

The theme **Sounds** has 77 effects that are only heard. Nine of them are [rooms and filters](#rooms-and-a-yard), which change how others sound. No recording is used: the editor makes them while they play, so rain never begins again and no two steps are the same.

<img src="../../img/Sound.png" alt="Near thunder as a picture of its tones, with bright bars at the beginning that get darker toward the right" width="720">

The picture shows what you hear. Time runs from left to right. High tones are at the top and deep ones at the bottom, and the brighter a square is, the louder is that tone. The bars below show how loud everything together is.

| Card | What it has |
|---|---|
| Rain that is heard | Light to heavy rain, and rain on leaves, wood, a tin roof, a tent and a lake |
| Wind that is heard | Wind over grass and in leaves, a howling wind, a mountain wind and a storm |
| Running water that is heard, waves that are heard, drops that are heard | From a trickle to rapids, from a lake shore to a storm, and a dripping tap |
| Fire that is heard | A torch, a campfire, a fireplace and a large blaze |
| Thunder, blasts that are heard, rockets that are heard | Near and far |
| Steps | Ten grounds, such as gravel, snow and wood, and a heavy person on stone |
| Hits that are heard, swings that are heard | Wood, stone, metal, glass, water and something soft, and blades and a rope |
| Magic that is heard, rewards that are heard | Spells, and short tunes for something that went well |
| Sounds that move | A bee, a passing car, and thunder that comes long after its flash |
| Rooms | A cave, a church, a small room, a forest and a long corridor |
| Filters | Behind a wall, under water, an old radio and a telephone |

- **Each has up to four sliders,** such as **Near drops** and **Rushing** for rain, or **Distance** for thunder. **Size** makes everything deeper, as if it were larger.
- **What goes on glides to a new number.** You hear a slider while you move it.
- **What plays once is heard again and again with Repeat,** a little different each time, as in a game. Take **Each time new** away to hear the same one again.
- **The page Every number** also has what it is made on, and the highest and lowest tones. `high` with 900 is rain heard from inside a house.
- **Rain, storms, the sea and rivers that you see are heard too,** and so is each step of the figure that leaves footprints. Their sound is on the page **Every number**, and in the same file.
- **Pause** makes it silent. **Slow motion** does not slow the sound.
- The notes of a reward can only be changed in its file.

### Rooms and a yard

For **Backdrop**, choose **Rooms and a yard**. You see a house with two rooms from above, with a yard and a street. The orange thing makes the noise, and the head is you. It looks up the picture, so its ears are on the left and right.

<img src="../../img/Rooms.png" alt="A house with two rooms seen from above. A dotted line goes from an orange thing in the cave through the door to a head in the living room" width="720">

- **Drag the orange thing or the head,** also through the doors, and listen. With headphones, the side is clearest. A double-click puts it back.
- **The dotted line is the way of the sound.** From another room it comes through the door, so it is duller and comes from the side of the door.
- **Noise** chooses what is heard. Every sound of the library can be it.
- **A room** takes the place of the left one. The rings show how long it echoes. You hear its echo only while you are in it.
- **A filter** changes the noise. Bright rings show the tones that are left: the outer ones are deep, the inner ones high.
- **What moves by itself,** such as the car, goes past you. Then you drag only the head. The pitch drops when the car has passed.
- **A forest has no walls,** but it echoes a little. Here it is a room too.

**In places with depth,** fires, waterfalls and thunder are heard from where you see them, so turn the view and listen. The **Old room** and the cave of the slime have an echo of their own.

## Move an effect or a lamp

Rest the mouse on the view, and handles appear:

- **Drag the white one** to move the effect or its lamp over the ground.
- **Drag the small handle above it** to raise or lower it, when the world has depth.
- **Drag the blue one** to move the second point. It is there when **Moves** below the view is not **Stands still**.
- **A double click** puts a handle back.

Without a mouse, go to the handles with the Tab key. The arrow keys move one, Page Up and Page Down raise and lower it, Home puts it back, and Enter goes to the other one. The place is only for trying and is not saved: in a game, the code decides where an effect starts.

| Effect | What to try |
|---|---|
| Street lamp | **Brightness** changes it the most. **Broken lamp** makes it flicker |
| Torch light (3D) | **Reach** decides whether it lights one person or the whole street |
| Stage lights | **Width** goes from three narrow spots to a stage that is lit everywhere. Where the three lights meet, their colors add up |

A lamp throws no shadows, so its light goes through houses and people.

## Light, blur and bending

These effects change how the whole picture looks, so what is behind them matters:

| Effect | What to try |
|---|---|
| Sun glare | **Glare** and **Sun**, in front of the low sun. The sun dazzles less when a tree covers it |
| Glowing metal | **White from** decides how hot metal must be to look white. More of it leaves the metal orange |
| Eyes in the dark | Wait until the light goes out. After a few seconds, one sees the room again |
| Close-up, Toy world | **Blur**, and the distance at which it begins |
| Focus that moves | Play it again to see the focus go from the near figure to what is behind it |
| Heat haze | It needs lines behind it, such as pillars or walls. Above calm ground, it can hardly be seen |
| Shock wave | **Force** and **Reach**. Slow motion shows how the ring bends the world |

The first six need a game with depth. Hot air and shock waves work in flat games too, and move by whole pixels in pixel art.

## Save it

- **Save** keeps your changes. The downloaded program writes them into `%APPDATA%\Shovelchick\sfxedtr\effects`, and you see your version from then on. To get the first one back, delete your file there. Started from the repository, it writes into the library itself, in `editors/SFXEDTR/src/data/effects`, and Git keeps the older versions.
- **Save as a new one** asks for a name and leaves the first one as it was.
- Nothing is saved by itself. When you close the window with changes, the editor asks first.
- **When the program stops unexpectedly,** for example because the power goes out, it offers your unsaved changes at the next start. It keeps a copy of them two seconds after each change.

## Copy it into a game

Under **Copy into a game**, choose a game and press **Copy**. The game gets a copy of the saved effect and its sounds, in `data/effects` and `data/sounds`. Started from the repository, the editor knows the games in it. For every other game, press **Another folder** once. The editor remembers it.

- **The copy belongs to the game.** When you change the effect in the library later, the game does not change.
- When the game already has the effect in another version, the editor asks before it replaces it.
- A copy does nothing by itself. The game's code has to start it, for example when something explodes. [Play an effect from the library](../../../../docs/man/AI-Guide.md#play-an-effect-from-the-library) shows how.

## Scenes

The page **Scenes** shows several effects playing together, all of them from the library:

| Scene | What plays |
|---|---|
| Storm at the lake | A thunderstorm, a howling wind, rain on the water and a torch in the hut |
| Winter evening | Soft snow, two street lamps and a cold wind, in the blue of dusk |
| Night of fireworks | A finale of rockets over a crowd of lanterns |
| Cave with a torch | Green slime, a torch and single drops, with the echo of a cave |

Choose a scene on the left. **From the beginning** starts it again. Under **In this scene** there is a button for each of its effects, and a click opens that effect on the page **Effect**, where you can change it. **Calm**, **Sound** and **Vibration** are the same switches as there. The thunder of the storm comes after its lightning, and in the cave every sound echoes.

A scene is a small file in `editors/SFXEDTR/src/data/scenes`. It names its effects, where each one stands, when it begins and how loud it is, and `check` finds mistakes in it. Games cannot use these files. A game starts its effects itself.

## The tour

**Play the tour** on the page **Scenes** shows every scene and then one effect of each theme, each for a few seconds, over the whole window. **Any key or click ends it.** It obeys **Calm**, **Sound** and **Vibration**. Which effects it shows, and for how long, is in `editors/SFXEDTR/src/data/tour.json`.

## Keys

| Key | What it does |
|---|---|
| F2 | Jumps between the saved version and yours |
| F3 | Plays the effect again |
| F5 | Reads the files again, for example after somebody changed them in a text editor. Your unsaved changes stay |
| Ctrl and S | Saves |
| Ctrl and Z | Takes the last change back |
| Ctrl and Y, or Ctrl, Shift and Z | Does it again |
| Tab, Shift and Tab | Go to the next or the previous control. A blue frame shows where you are |
| Arrow keys | Move a slider, a line between two areas or the choice in a list, or go to the control beside this one. With Shift, a slider moves ten times as far |
| Enter, space bar | Press a button, or open a choice. In the picture of a curve, they go to the next point |
| On the bars of the timeline | Up and down choose a part, left and right move it, and Page Up and Page Down make it longer or shorter |
| On the numbers of the timeline | Left and right move through the time. Home goes to the beginning, and End to the end |
| In the picture of a curve | The arrow keys move the chosen point, and Delete removes it |
| Escape | Closes what is open. In a field, it brings back the text from before |

On a Mac, use the Command key instead of Ctrl.

With the mouse, you can also drag the lines between the areas. A double click on a line brings back the first size. The number beside each slider can be typed.

## The page for trying the controls

**Try the controls** has every kind of button, slider and field that the editor uses. Nothing on it is kept, and nothing can break.

## The size of everything

Texts and controls follow the size that is set in Windows. **Size** at the top right makes them larger or smaller on top of that.

***

❰ [Back to the editors](../../../README.md)
