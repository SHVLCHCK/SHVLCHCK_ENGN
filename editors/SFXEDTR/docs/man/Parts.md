# Parts

This page is about what an effect is made of. An explosion is not one thing. It is a flash, a ball of fire, sparks, smoke and a bang, and each of these is a part. The page **Parts** shows them all, and you can change every number in them.

![A big blast on the page Parts, with five numbered places](Parts.png)

1. The list of parts, in the order in which they begin. The number in front says after how many seconds.
2. Buttons for the chosen part.
3. **Add a part**.
4. The [timeline](Timeline-and-Curves.md), with a bar for each part.
5. The values of the chosen part.

An effect can have 32 parts. Skies, water, materials and sounds have none. They have the page **Every number** in its place, with the same kinds of fields.

## The buttons below the list

| Button | What it does |
|---|---|
| **Copy part** | Makes a second one just like it |
| **Delete** | Takes the part away. What waited for it still begins at the same moment |
| **Up**, **Down** | Change which one is drawn in front, when two begin at the same moment |
| **Off** | Leaves the part out, also in a game, until you press the button again |
| **Show alone** | Shows only this part, with what it needs. This is only for looking |

![Show alone is pressed for several parts of a blast, one after the other](Show-Alone.gif)

**Show alone** is the best way to find out what a part does in an effect of the library.

## Add a part

1. Press **Add a part**.
2. Choose a **Kind**.
3. Click one in the list below. All of these look good already.
4. Press **Add it**.

![The list of parts that are ready, with the button Add it below](Add-a-Part.png)

At the end of the choice **Kind**, you also find the parts of every other effect. So you can take the smoke of a campfire for a dragon.

## The kinds of parts

There are thirteen kinds. A picture shows ten of them:

![Ten pictures: sparks, fire, splinters of wood, sparks with tails, a magic circle, lightning, a lamp, a ring of bent air, a number, and cracked ground](Kinds-of-Parts.png)

| Kind | What it is | Good for |
|---|---|---|
| **Sparks and specks** | Many small points or pictures that fly | Sparks, glitter, embers, leaves, dust in the light |
| **Smoke and fire** | Soft clouds | Fire, smoke, steam, clouds of dust |
| **Solid pieces** | Pieces with edges that tumble and fall | Stones, splinters of wood or glass, crystals |
| **Bands and tails** | A band behind something that flies | The tail of a rocket, the swing of a blade |
| **Flash, ring and pattern** | One flat shape or painted pattern | A flash, a ring that runs outward, a magic circle, a warning area |
| **Beams and lightning** | A line from one place to another | Lightning, a ray of light |
| **Light on the surroundings** | Light that falls on everything around the effect | A fire that lights the ground, a lamp |
| **Shake, freeze and flash** | What one feels, and doesn't see | A strong hit: the view shakes, or everything stands still for a moment |
| **Sound** | A sound that plays with the effect | A bang, a hiss, crackling fire |
| **Bent air** | Bends what is behind it, like glass | Hot air above a fire, a shock wave |
| **Numbers and words** | Text that pops up | Damage, "Miss" |
| **Marks that stay** | A mark that the effect leaves behind | Burned or cracked ground |
| **Changes to a figure** | Changes a figure or a thing, not the space around it | A white flash on somebody who was hit, a thing that burns away |

[Every value](Every-Value.md) lists what each kind can have.

## Change a value

- Drag the name of a number to the side. This is the fastest way.
- Or type into the field.
- Rest the mouse on a name to read what it does.

The values that matter most come first. **Show everything** has the rest. In it, **Add a value** gives the part something new, such as wind, and **Remove a value** takes something away.

### Look closer at one number

Click the name of a number, and more appears below it:

![The number Size is open, with five numbered places](One-Number.png)

1. **It is** says whether the number is always the same, or lies **By chance between two**. Real things are never all of one size, so chance between two often looks better.
2. **Over time** lets it change. The [curves](Timeline-and-Curves.md#curves) say how.
3. The picture of the curve.
4. **Control** says which slider on the page **Simple** changes this number.
5. **Keep it in variations** protects it from [variations](Variations.md).

Click the name again to close it. The small picture beside each name shows whether it has two numbers or a curve.

### Colors

A part doesn't have a color of its own. It uses one of the colors of the effect, and these have names. Choose another name to give the part another color. Click the field beside the name to change the color itself, which changes every part that uses it. **A new color** gives this part its own.

## When a part begins

![The first values of a part, with three numbered places](Begins.png)

1. **Begins** says what the part waits for. **With the effect** is at the beginning. It can also begin with another part, or after another part has ended. When you then make the flash longer, the smoke waits for it.
2. **Wait** adds some seconds.
3. **They come** is there for kinds that have many things, such as sparks.

| They come | What happens |
|---|---|
| **All at once** | Like a burst |
| **One after the other** | A certain number, spread over some time |
| **A stream for a while** | New ones all the time, for some seconds |
| **A stream until the end** | New ones until a game ends the effect, such as for a campfire |

## Parts that burst into others

A rocket flies up, and a ball of stars appears where it ends. The rocket bursts into the stars.

![The heading Bursts into with five parts, and a choice for another one](Bursts.png)

1. Choose the part that flies, and tick **Show everything**.
2. At **Bursts into**, take **Another part**.

That part then no longer begins by itself. It begins wherever one of the flying things is when its time is over. **Remove** takes it out again. It works for sparks, smoke and pieces.

## Bands behind things

![A band whose value Behind is set to the part Trails](Bands.png)

A part of the kind **Bands and tails** has the value **Behind**. Choose a part with things that fly, and each of them gets a tail. Without one, the band is behind the effect itself. You then see it only when the effect moves, so choose **There and back** at **Moves** below the view.

## Patterns

Shapes, beams, warning areas and changes to a figure can have a painted pattern. Click the small picture beside **Pattern** to see all 26, and click one to take it.

![All patterns, such as honeycomb, cracks, runes and clouds](Patterns.png)

- **Second pattern** and **Mixed** put two together: both at once, either of them, one without the other, or one that bends the other.
- **Seen where** says which part of the shape is painted, such as a ring or only the edge.
- **How fine** says how small the pattern is.
- **Flow right**, **Flow up**, **Stretch** and **Swinging** move it.
- **Grows for** says how many seconds it takes to grow, and **Grows how** in what order: in spots, outward, upward, piece by piece, or around like the hand of a clock.
- **On a ball** and **On a wall** lay it on a ball, or let it stand like a wall.

***

❰ [Back to the manual](README.md)
