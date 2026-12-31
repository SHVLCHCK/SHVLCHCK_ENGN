# Fire, hits and magic

This page shows what the library has of fire, smoke, blasts, swings, shots, hits, magic, things that break, and rewards. For each kind, it says how the editor shows it and what to try first.

The tables say which controls change each effect the most. They are on the page **Simple**.

## Fire, smoke and blasts

![Six pictures: a candle, smoke from a chimney, a small pop, a blue blast, golden fireworks, and fireworks that crackle](Fire.png)

| Group | Effects | What changes them the most |
|---|---|---|
| Fire | Candle, campfire, torch, burning house | **Flames** or **Fire**, **Smoke**, and **Light** or **Sparks** |
| Smoke | Chimney smoke, steam, dust cloud | **Amount** or **Thickness**, **Height** or **Pressure**, and **Wind** or **Spread** |
| Embers and ash | Rising embers, falling ash | **Amount**, **Speed** and **Glow** |
| Explosions | Small pop, big blast, magic burst, plasma blast, poison cloud | **Size** at the top, **Fireball** or **Force**, and **Smoke** or **Light** |
| Fireworks | Golden willow, colored ball, crackling stars, finale | **Width** or **Size**, **Stars** or **Rockets**, and **Length** or **Time** |

- Look at them in all three styles. The realistic ones are soft. A cartoon has hard edges and few colors, and pixel art has whole pixels.
- **Slow motion** shows how a blast is made: first the flash, then the fireball, the ring and the stones, then embers, and smoke at last.
- Nothing flashes more than three times in one second, also in the finale. **Calm** makes the flashes softer.
- When too much happens at once, a game leaves out smoke and lamps first, so that every hit is still seen.

## Swings, shots and hits

Most of these effects are shown in the training yard. A figure hits a post with the weapon that fits the effect, again and again.

![A figure hits a wooden post with a heavy axe, and splinters fly](Training.gif)

- **Post of** changes what the post is made of: wood, stone, metal, earth or water. Something else flies off each time, with another sound.
- **Freeze, shake** turns off everything that makes a hit strong. Play a hit with it and without it to see how much it does.
- **Vibration** lets a connected gamepad vibrate with the strong hits. **Slow motor** and **Quick motor** in **Shake, freeze and flash** set how strongly.
- The sparks are effects of their own, in the group Hit sparks. When you save a change to them, every weapon in the yard uses it.

| Group | Effects | What changes them the most |
|---|---|---|
| Swings | Sword, heavy axe, double cut, claws, whip | **Length** and **Width** |
| Hit sparks | Metal, stone, wood, earth, water | **Freeze**, **Shaking**, and how much flies off |
| Digging | Soil from a shovel, running mound, burst from the ground, clod bursts | **Amount** or **Clods**, and **Height** or **Force** |
| Hit on a figure | White flash, outline, outline through walls, copies behind a dash | **Strength**, and the color |
| Heavy hit | Freeze and zoom, ground slam | **Freeze** and **Shaking** |
| Comic hit | Black and white moment, speed lines | **Time** and **Freeze** |
| Shots | Pistol, shotgun, cannon, flying shell, and where it hits | **Flash**, **Smoke** and **Shaking** |
| Bullets | Ricochet, bright trail | **Length** and **Speed** |
| Warning areas | Circle, slice, strip | **Size** and **Time** |
| Marks | Scorch mark, crack, bullet hole | **Size** |
| Numbers and words | Damage, critical hit, healing, miss | **Size** and **Height** |

Why a hit feels strong: it is a small sequence. First comes the contact, with sparks and a sound. Then everything stands still for a few hundredths of a second, and only the sparks move. Then come the shake and the recoil. **Slow motion** shows it. A little more **Freeze** often does more than a lot more **Shaking**.

- **Numbers and words** are only examples here. In a game, the code says what they show.
- A warning area fills up until the hit comes. It has a bright edge and a moving front, so that nobody has to tell colors apart.
- **Marks** stay on the ground or the wall for a while. In a flat game, they are a picture that lies there.
- For your own effect, [**Set up this page**](Simple-Controls.md#set-up-this-page) has **Shown with**, which says what weapon the figure uses.

## Magic

Beams, lightning, missiles and shields are shown with two figures who stand opposite each other. One casts, and the other is hit.

![Six pictures: a beam, lightning from one figure to the next, a shield of honeycomb, a portal, a magic circle, and a figure turned to ice](Magic.png)

- Click on a shield to hit it, as often and at as many places as you like. The other figure throws something at it again and again, too.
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

- Each condition has a sign, such as crystals at the feet or stars around the head. So nobody has to tell colors apart, and a figure can have two at once.
- Lightning is the same again until you press **New chance**.
- A black hole bends what is behind it. Look at it in front of something with details, and not in the dark.

Many of these effects have a painted pattern, such as honeycomb, cracks or runes. [Patterns](Parts.md#patterns) shows all of them and how to change one.

## Break and dissolve

What breaks is shown with a row of bricks. A glowing ball hits the brick that fits the effect first, and then the others.

![A glowing ball hits a brick of glass, which flies apart into long splinters](Breaking.gif)

- The bricks break in 3D and in 2D. Choose another **Backdrop** to see both. In 3D the pieces are solid, and in 2D they are pieces of the picture.
- Each brick uses the effect of its own material. When you save a change to **Breaking clay**, the clay brick breaks that way with the other three effects too.
- **Slow motion** shows that all pieces together are the whole brick at first.
- What is hidden is shown at night, because by day everything would be seen. The lamp moves by itself.

| Group | Effects | What changes them the most |
|---|---|---|
| Shattering | Glass, clay, metal, earth | **Force**, and **Splinters**, **Pieces**, **Plates** or **Crumbs** |
| Dissolving | Burning away, blown to dust, melting into light, appearing | **Time** and **Glowing edge**, or **Grains** for dust |
| Teleport and hologram | Teleport, hologram, lost signal | **Light**, **Clearness** and **Strength** |
| Hidden things | Seen in lamplight, scanner, invisible shimmer | **Glowing edge**, **Line** and **Time** |

What a thing breaks like is on the page **Parts** at **Breaks like**. There you can also choose the pattern through which something dissolves, and where it begins.

## Rewards and signs

![A coin on its way to a counter, a treasure chest with rays and coins, and the words LEVEL UP in golden light](Rewards.png)

The cards **Picking up**, **Celebration**, **Combo and countdown**, **Treasure** and **Shine** are for a game that wants to say "well done" or "look here". They are shown in a small shop: something on a table is picked up and flies to where coins are counted, a chest opens, or a shine runs over one of three cards. In a game, the effect needs to know [where the counter is](../../../../docs/man/AI-Guide.md#rewards-and-signs).

The shine and the soft pulsing are for 2D. A bar that follows late, such as for health, is no effect, and [the guide](../../../../docs/man/AI-Guide.md#rewards-and-signs) shows how a game draws it.

***

❰ [Back to the manual](README.md)
