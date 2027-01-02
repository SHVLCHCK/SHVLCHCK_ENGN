# Figures

## What it does

**Finished pictures:** every position of the figure is a small picture, and they are shown one after another. While it walks, the next picture comes after a part of the way and not after a time, so the feet do not slide. The top line says which picture it is.

![A figure of a few squares walks to the left](../../docs/man/img/finished-pictures.png)

**With joints:** the figure is made of parts that turn at joints. It can wave while it walks, and wear a hat, and nobody has drawn a picture of either. It can be seen from every side and stands in a room in 3D.

![A figure of blocks with a yellow hat waves while it walks through a room](../../docs/man/img/with-joints.png)

Large people who speak are in [Story](../Story/README.md).

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| **Finished pictures:** which pictures belong to standing, walking and waving, and how fast | [placeholder_figure.json](../data/figures/finished-pictures/placeholder_figure.json) | [PicturesSpace.cs](FinishedPictures/PicturesSpace.cs) | [Shvlchck.Animation](../../../../src/Shvlchck.Animation) |
| **Finished pictures:** the pictures | [pictures.json](../../art/pictures.json), and then [the small program](../../docs/man/README.md#the-few-pictures) | None | None |
| **Finished pictures:** the map | [placeholder_pictures.json](../data/figures/finished-pictures/placeholder_pictures.json) | The same | [Shvlchck.TopDown](../../../../src/Shvlchck.TopDown) |
| **With joints:** what the figure can do | [placeholder_movements.json](../data/figures/with-joints/placeholder_movements.json) | [JointsSpace.cs](WithJoints/JointsSpace.cs) | [Shvlchck.JointedFigures](../../../../src/Shvlchck.JointedFigures) |
| **With joints:** its parts and joints | [placeholder_person.json](with-joints/placeholder_person.json), and then the command `figures games/Spaces` | None | The same |
| **With joints:** the room and the size | [placeholder_joints.json](../data/figures/with-joints/placeholder_joints.json) | The same | [Shvlchck.MapRooms](../../../../src/Shvlchck.MapRooms) |

**From blocks to pictures:** in the guide, [An animation](../../../../docs/man/AI-Guide.md#an-animation) plays pictures that you have drawn, and [Somebody with joints](../../../../docs/man/AI-Guide.md#somebody-with-joints) says how blocks become a person, and how other pictures take their place.

## What usually goes wrong

- **Changes in `data/figures/with-joints/placeholder_person.json` are lost.** The command `figures` writes that file and the picture beside it. Change the one in `src/Figures/with-joints`.
- **The feet slide.** Walking needs `framesPerUnit` for finished pictures, and `roundLength` for joints. Both count the way. With `framesPerSecond` or `seconds`, they count the time.
- **The figure stops walking while it waves.** Play the second movement with `PlayOver`, and say with `UseOverFor("legs", 0)` that the legs stay with the first one.
- **The end of waving is never seen.** `HasEnded` counts only for an animation with `"repeats": false`.
