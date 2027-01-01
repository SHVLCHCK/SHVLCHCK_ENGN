❰ [Back to the engine design](../Engine-Design.md)

<div align="center">

  <img src="../../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Figures</h1>

</div>

The engine has three ways to show somebody who moves. **Animation** plays small pictures one after another. **Figures** are large people for conversations, seen from the front, with feelings. **Jointed figures** have arms and legs that turn, and stand in a 3D world.

## Libraries

| Library | What it does | Uses |
|---|---|---|
| `Shvlchck.Animation` | Sheets with many small pictures, and playing them | `Core`, `Graphics` |
| `Shvlchck.Figures` | Large people made of parts: faces, feelings, blinking, and mouths that follow a voice | `Core`, `Graphics` |
| `Shvlchck.JointedFigures` | People and animals with joints, seen from all sides | `Core`, `Graphics` |

## Public names

- **Animation:** `AnimationSheet`, `SpriteAnimation`, `AnimationPicture`, `AnimationPlayer`, `AnimationViewer`
- **Figures, the files:** `FigureFile`, `FigurePart`, `FigureCell`, `FigureValue`, `FigureRange`, `FacesFile`, `PersonFaces`, `FaceNumbers`, `FigureMovementFile`
- **Figures, showing them:** `FigureGroup`, `FigureMember`, `FigureGoal`, `FigureMovement`, `FigureStage`, `FigurePlace`, `FigureAnchor`, `FigurePicture`, `ShownFigure`, `FigureSpeech`, and the settings `FigureBlinking`, `FigureDelays`, `FigureSpeaking`, `FigureSwinging`, `FigureTurning`, `FigureWaiting`, `FigureWalking`
- **JointedFigures:** `JointedFigureFile`, `JointedFigure`, `JointedBuild`, `JointedMovementsFile`, `JointedMovement`, `JointedMovementCheck`, `JointedPlayer`, `JointedActor`, `JointedMoment`, `JointedPictures`, `JointPlace`, `JointHold`, `JointSwing`, `ViewDirections`, and the entries of the files

Errors: `SHV9001` for a sheet or an animation.

## Decisions that hold

**Animation**

- **All pictures of a sheet have one size and are in one file.** `AnimationSheet.Load` takes the names that the code needs, so a missing one is found at the start.
- **Pictures follow the rules, never the other way round.** A warning ends in the picture exactly when the attack begins, whatever times a data file has.

**Large people**

- **Each part is a picture of its own over the others.** So a mouth can follow a voice and eyes can blink at any time, and no sheet has to hold every combination.
- **Numbers choose the pictures,** such as `headTurn`, `lids` and `mouthOpen`. No picture is turned or scaled, which keeps pixel art sharp.
- **A change goes at most one picture further in a step.** Eyes go first, then the head, then the body, and hair swings after.
- **A feeling is the usual face, then the feeling, then what this person does differently.**

**People with joints**

- **Two files:** one for the figure with its joints, one for its movements. So several figures can share movements.
- **Joints have depth.** Which part covers which is worked out for each side.
- **To look the other way, pictures are mirrored and joints are not.** Otherwise a sword would change hands.
- **A dark shape of the whole figure is drawn first, then the insides.** That gives one outline around everybody.
- **`Play` moves the whole body, `PlayOver` only some limbs.** So somebody can walk and strike.
- **`HasReached` and `FindMoment` tell when a movement reaches a moment,** such as the strike.
- **The names begin with `Jointed`,** because `Figures` was taken.

## What is still weak

- Large people are seen from the front only and have no legs that walk. No program in the engine draws their parts. The art programs of the games do, with `tools/Shvlchck.PixelArt`.
- Jointed figures look right from a camera up to 60 degrees above the ground. Their feet do not find uneven ground.
- A jointed figure needs about 8 MB of graphics memory. All seven large people of Well, Spoken need 93 MB.
- Model files, such as glTF, cannot be read.

## Read next

- [The space Figures](../../../games/Spaces/src/Figures/README.md) in the new Common Ground, to see a figure of finished pictures and one with joints. Large people are in [the space Story](../../../games/Spaces/src/Story/README.md)
- [An animation](../../man/AI-Guide.md#an-animation), [A person with two feelings](../../man/AI-Guide.md#a-person-with-two-feelings) and [Somebody with joints](../../man/AI-Guide.md#somebody-with-joints) in the guide, and the manual [Figures](../../man/Figures.md)
- [The rules for large people](../../../.github/agents/SHVLCHCK-Scenes.agent.md) and [for jointed figures](../../../.github/agents/SHVLCHCK-RoomsAndThings.agent.md)
- The command [`figures`](../../man/Command-Line.md#figures), which draws and checks jointed figures

**History:** steps 26, 33, 74, 77, 114 to 116, 125 (K), in [the old design document](../Engine-Design.md#the-history-of-the-steps).

***

❰ [Back to the engine design](../Engine-Design.md)
