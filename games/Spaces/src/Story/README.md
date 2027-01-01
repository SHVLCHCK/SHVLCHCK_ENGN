# Story

## What it does

**Talking:** two green blocks have something to say when you stand beside them. The first one asks you to greet the second one. What you answer is remembered as a fact, and both say something else later because of it. The top line shows the facts.

![The green block asks something, and there are two answers](../../docs/man/img/talking.png)

**Large people:** a small scene with two blocks that fill the picture. They come and go, blink, and show what they feel. You can go back to the last choice, and the scene begins in another way when it knows that you have told the joke.

![A large blue block asks what to do, and there are two answers](../../docs/man/img/large-people.png)

## Which files to change

Change the data first. Most ideas need nothing else.

| To change | Data | Code | Engine |
|---|---|---|---|
| **Talking:** what somebody says, the answers and the facts | [placeholder_green-block.json](../data/story/talking/placeholder_green-block.json), [placeholder_other-green-block.json](../data/story/talking/placeholder_other-green-block.json) | None | [Shvlchck.Conversations](../../../../src/Shvlchck.Conversations) |
| **Talking:** who is there, the map and the box with the text | [placeholder_talk.json](../data/story/talking/placeholder_talk.json) | [TalkSpace.cs](Talking/TalkSpace.cs) | [Shvlchck.StoryMaps](../../../../src/Shvlchck.StoryMaps) |
| **Large people:** the scene | [placeholder_scene.json](../data/story/large-people/placeholder_scene.json), and [placeholder_story.json](../data/story/large-people/placeholder_story.json) for the list of scenes | None | [Shvlchck.Scenes](../../../../src/Shvlchck.Scenes) |
| **Large people:** who they are, their colors and where they stand | [placeholder_people.json](../data/story/large-people/placeholder_people.json) | [PeopleSpace.cs](LargePeople/PeopleSpace.cs) | The same |
| **Large people:** faces and how they move | [placeholder_faces.json](../data/story/large-people/placeholder_faces.json), [placeholder_movement.json](../data/story/large-people/placeholder_movement.json) | None | [Shvlchck.Figures](../../../../src/Shvlchck.Figures) |
| **Large people:** the parts of the body | [placeholder_person.json](../data/story/large-people/placeholder_person.json), and the picture in [pictures.json](../../art/pictures.json) | None | The same |

Somebody new to talk to needs a file with the conversation, a line in `people` of `placeholder_talk.json`, and a mark with the same name on the map.

**From blocks to pictures:** in the guide, [Draw a map seen from above](../../../../docs/man/AI-Guide.md#draw-a-map-seen-from-above) draws the people on a map, and [What a figure needs](../../../../docs/man/AI-Guide.md#what-a-figure-needs) and [A person with two feelings](../../../../docs/man/AI-Guide.md#a-person-with-two-feelings) lead to large ones.

## What usually goes wrong

- **Somebody never says the new words.** A conversation begins at the first of its `beginnings` whose facts are right. Put the one with the most facts first, and the one without any last.
- **The check says that no way leads to a part.** That part belongs to a beginning that needs a fact from outside the scene. Give `StoryExplorer.Explore` the facts with which the game can begin, as the test of this space does.
- **The same press ends one conversation and begins the next.** `TalkSpace.cs` does nothing else in the step in which a conversation ends.
- **A feeling is missing.** Everybody in `placeholder_people.json` needs a place in `placeholder_faces.json`, also when only one feeling is different.
