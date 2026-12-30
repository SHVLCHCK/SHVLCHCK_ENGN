# Every message about a mistake

This page is for looking something up. [When something goes wrong](Problems.md) comes first, and has the messages that you are likely to see.

The editor does not let you save an effect that has a mistake. It says "It cannot be saved like this." and then one of these messages. Each one says what is wrong and what helps. Three dots stand for a name or a number from your effect.

Names between single quotes are those in the file. [Every value](Every-Value.md) says what they are called on the screen.

A program writes this page from the code that finds the mistakes, so none is missing.

## In an effect

These are about the effect as a whole, its colors, its controls and its curves, and about effects without parts.

- In a world with depth, use a 'material' that shines and lets light through.
- It bends a picture, and a world with depth has none.
- The file has …
- …. It needs exactly one of 'parts', …. Only 'wind' and 'weather' can be together, and with 'parts'. A file that is only heard has a 'sound', a 'room' or a 'filter' instead.
- 'parts' has … parts. It must have 1 to ….
- All parts are switched off, so the effect does nothing. Remove 'isOff' from one of them.
- 'views' is empty. Write "2d", "3d" or both.
- '….…' changes nothing for "…", but only for …. Remove it, or change 'form'.
- 'sky.…' changes nothing with 'hour', because the time says it. Remove it, or remove 'hour'.
- 'sky' has no '…'. Add it, or write 'hour', so that the time of the day says what the sky and the light look like.
- 'sky.…' changes nothing without …. Remove it, or add that.
- 'water' has both 'waveHeight' and 'flowSpeed', but a sea does not flow. Remove one of them.
- 'water.waveHeight' needs 'waveLength', which says how far it is from one wave to the next.
- 'water.waveHeight' is …, but waves with a length of … break when they are higher than a seventh of that. Write at most …, or make 'waveLength' longer.
- 'water.…' changes nothing without waves. Remove it, or add 'waveHeight'.
- 'water.…' changes nothing in still water. Remove it, or add 'waveHeight' for a sea or 'flowSpeed' for a river.
- 'material.…' needs '…', which is the name of one of the 'colors'.
- 'wind.haze' needs 'hazeColor', which is the name of one of the 'colors'.
- 'grass.dryness' needs 'dryColor', which is the name of one of the 'colors'.
- 'weather.lightningFar' is less than 'lightningNear'. Write the larger number there.
- 'wind.haze' and 'weather' are both here, but there is only one haze. Write it as 'weather.haze'.
- The kind "fog" is only for a flat view. Write \["2d"] into 'views'. A world with depth has fog in 'sky.groundFog'.
- 'weather.…' changes nothing for "fog", because nothing falls. Remove it. 'amount' says how much the fog hides, and 'hazeColor' is its color.
- 'marks' needs something in which one sees them: a 'material' that is no glass, a 'weather' of the kind "snow", "hail" or "ash", 'grass', or a 'sky' with 'groundFog'.
- 'sound.…' changes nothing for "…", but only for …. Remove it, or change 'kind'.
- 'sound' has no 'ground', which says on what one hears a "…". Add one of ….
- 'sound.ground' is "…", which "…" does not have. Write one of ….
- 'sound.notes' has … notes. It must have 1 to ….
- 'sound.low' is not lower than 'sound.high', so nothing is left between them. Lower it, or raise 'high'.
- '…' is only for a file that is only heard. Put it into a file of its own.
- 'room' has to be alone in its file, because all sounds near the listener echo in it. Put the 'sound' or the 'filter' into another file.
- 'filter.low' is not lower than 'filter.high', so nothing is left between them. Lower it, or raise 'high'.
- 'movement' needs a 'sound' that moves. Add it, or remove 'movement'.
- 'movement' has no 'speed', which "…" needs. Add it, or write "still".
- 'movement.speed' changes nothing for "still". Remove it, or change 'kind'.
- 'movement.reach' is not more than 'distance', so the sound would never be heard. Raise it.
- … is only for a world with depth. Write \["3d"].
- … is only for a flat view. Write \["2d"]. …
- '….…' changes something only in a flat view. Remove it, or add "2d" to 'views'.
- '….…' changes something only in a world with depth. Remove it, or add "3d" to 'views'.
- '….…' changes nothing without …. Remove it, or add that.
- '…' changes nothing in this effect. Remove it.
- There is no such color in 'colors'.
- Nothing uses the color "…", so changing it would change nothing. Remove it, or use it.
- "…" is one of the usual curves, which look the same in every effect. Choose another name.
- The curve "…" needs at least two points.
- The points of the curve "…" are not in order. Each 'at' must be larger than the one before.
- There is no such curve.
- '….id' is "…", which something else is called already. Choose another id.
- '…' has both 'startWith' and 'startAfter'. Remove one of them.
- There is no part with this id.
- No part with this id has things that fly.
- The part "…" begins when the game ends the effect, but would then never end. Give it 'seconds'.
- The part "…" waits for itself, directly or through other parts, so it would never start. Let one of them start by itself.
- 'controls' has … controls. It can have …, so that they are seen at once.
- '….value' is higher than the control goes. Lower it, or raise 'most'.
- The control "…" changes nothing. Write into 'changes' what it changes, such as "smoke.count".
- There is no such value.
- '…' is "…", but the file does not have that value, or it is 0 or no number. The control would change nothing.
- There is no such art style.
- The effect was made for the style "…", so its values belong into the parts. Move them there.
- The values of '…' do not fit. …
- The effect flashes … times in one second. More than … can make people ill, so let some of them start later or at the same moment. Lamps that are bright for a moment count too.
- Did you mean "…"?
- '…' is "…". … …

## In a part

These are about the values of one part, which do not fit each other.

- '…' needs either 'count' for a certain number, or 'perSecond' for a stream, and not both.
- '…' has none of 'shake', 'flash', 'freeze', 'zoom', 'blackAndWhite', 'vibrateSlow' and 'vibrateQuick', so nobody feels it. Add one of them.
- '….isSwapped' is only for black and white. Remove it, or add 'blackAndWhite'.
- '….text' has … letters. It needs from 1 to …, because it is gone after a moment. Write a short word.
- '….…' is only for a …. Remove it, or change 'form'.
- '….glowColor' is only for a scorch that still glows. Remove it, or add 'heat'.
- '….heat' needs a color for the embers. Add 'glowColor'.
- '….…' is only for …. Remove it, or change 'form'.
- '…' goes over the figure bit by bit, so it must be known how long that takes. Give it 'seconds'.
- '….…' is only for two patterns. Remove it, or add 'secondPattern'.
- '…' can only be one of these: 'onBall', 'onWall' and 'liesOnGround'. Remove the others.
- '….heightForWidth' does not fit 'onBall', because a ball is as high as wide. Remove one of them.
- '….changesPerSecond' is only for a beam that flickers. Remove it, or add 'flicker'.
- '….…' is only for a pattern that runs along the beam. Remove it, or add 'pattern'.
- '….material' is only for the 'own' pieces of a figure. Remove it, or change 'form'.
- '….…' does not fit the 'own' pieces of a figure, which all begin at once as they were in it. Remove it, or change 'form'.
- '….size' must be 1, or a curve such as "shrink", because the 'own' pieces of a figure begin as large as they were in it.
- '….fromGround' is only for a crystal. Remove it, or change 'form'.
- '….full' is only for a circle, a slice or a strip. Remove it, or change 'form'.
- '….openDegrees' is only for a slice. Remove it, or change 'form'.
- '….isSwing' is only for a ribbon behind the effect itself. Remove it, or 'behind'.
- '….color' is only for a flash, and there is none. Remove it, or add 'flash'.
- '….changesPerSecond' is only for a light that flickers. Remove it, or add 'flicker'.
- '….…' is only for a cone of light. Remove it, or add 'coneDegrees'.
- '….ringWidth' is only for a ring. Remove it, or change 'form'.
- '….waveLength' is only for heat. Remove it, or change 'form'.
- '….rays' is only for a star or lines. Remove it, or change 'form'.
- '….heat' needs a color for the fire. Add 'glowColor'.
- '….…' is only for fire, and this is smoke. Add 'heat', or remove it.
- '….bounce' needs a ground. Say with 'groundBelow' how far below the effect it is.
- '….circleWidening' changes nothing without 'circleDegrees'. Add that, or remove it.
- '….burstAfter' needs 'burstInto', which says into what they burst.
- '….burstAfter' is longer than 'life', so none of them would ever burst. Make it shorter.
- …, so that is when it begins. Remove '….…'. 'start' can make it wait.
- …, so all of them must begin at once. Give it 'count', without 'perSecond' and 'seconds'.
- …, but a ribbon needs something to follow. Write into 'behind' of the ribbon what that is.
- …, so it must end by itself. ….
- …, so it can begin many times, and "…" cannot wait for it. Let it wait for another part.
- "…" has a ribbon behind it already. Only one can be there.
- '…' begins with each thing of "…". Remove 'start'.

## In any file

These are about how a file is written. You see them when somebody changed it in a text editor.

- The file is larger than … MB. Split it into smaller files.
- The file is not saved as UTF-8 text. In a text editor, save it again with the encoding UTF-8.
- The whole file must be a group of values. Put { at the start and } at the end.
- '…' is …. It must be …. …
- '…' does not name a data file. …
- '…' is missing. It must be …. Add it to the group that starts on this line.
- Remove it, or check its spelling.
- Did you mean "…"?
- There is no value named "…"…. …
- Add it to the file.
- Add it to the group that starts on this line.
- '…' is missing. It must be …. …
- '…' is already on line …. Remove one of them.

## In a scene

Only somebody who writes a scene sees these.

- A scene needs at least one effect.
- Solid things need a place with depth.
- Only a dark or a bright wall can have a crowd in front of it.
- There is no effect "…".
- "…" is not made for a ….
- "…" sets up a whole place, so it has to be the first effect of the scene.

***

❰ [Back to the manual](README.md)
