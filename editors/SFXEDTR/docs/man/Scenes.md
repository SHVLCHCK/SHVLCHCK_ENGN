# Scenes and the tour

This page is about seeing several effects at once, as in a game, and about a show of the whole library that runs by itself.

![Four scenes: a storm at a lake, a winter evening, a night of fireworks, and a cave with a torch](Scenes.png)

## Scenes

The page **Scenes** shows several effects playing together, all of them from the library:

| Scene | What plays |
|---|---|
| Storm at the lake | A thunderstorm, a howling wind, rain on the water and a torch in the hut |
| Winter evening | Soft snow, two street lamps and a cold wind, in the blue of dusk |
| Night of fireworks | A finale of rockets over a crowd that holds lanterns |
| Cave with a torch | Green slime, a torch and single drops, with the echo of a cave |

![The page Scenes with four numbered places](Scenes-Page.png)

1. Click a scene to see it.
2. **From the beginning** starts it again, and **Play the tour** begins [the tour](#the-tour).
3. **In this scene** has a button for each effect that plays.
4. The switches are the same as on the page **Effect**.

A click on one of these effects opens it on the page **Effect**, where you can change it. The thunder of the storm comes after its lightning, and in the cave every sound echoes.

A scene is a small file in `editors/SFXEDTR/src/data/scenes`. It names its effects, where each one stands, when it begins and how loud it is, and `check` finds mistakes in it. Games cannot use these files. A game starts its effects itself.

## The tour

![The tour shows a storm at a lake over the whole window, with a torch under a roof](Tour.png)

**Play the tour** on the page **Scenes** shows every scene and then one effect of each theme, each for a few seconds, over the whole window. Any key or click ends it. It obeys **Calm**, **Sound** and **Vibration**. Which effects it shows, and for how long, is in `editors/SFXEDTR/src/data/tour.json`.

***

❰ [Back to the manual](README.md)
