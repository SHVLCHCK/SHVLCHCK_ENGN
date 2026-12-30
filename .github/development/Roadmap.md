# SHVLSHCK_ENGN: Development roadmap

## Prototypes

See [Roadmap](../../docs/ROADMAP.md)

## Stand alone sequels

- Atherfall III
- Footballs 2
- Gloom & Glitter 3
- NOXXAZ II
- Survive This! 3!
- Racing Street 3!
- Super Fighting Fight II Turbo
- Sanctum of Ashes III
- The Lamp of Brinewick III

## Other

- Better title screen/menus
    - Animated

- save screenshots/videos

When you start the shelf and click the "Make it with an AI agent" button, the two column window shows up.

All of the components should have a short tooltip that explains what it is for.

I don't think we need the left column, and it probably make more sense to have one screen that looks like this:

```
You can read more about this process {here} <-- link that opens `https://shvlchck.github.io/SHVLCHCK_ENGN/docs/html/New-Game-Prompt.html` in a browser

REQUIREMENTS
------------
- Windows or MacOS (Apple Silicon)
- {.NET 11 SDK} <-- link that opens the .NET 11 SDK download page in a browser
- An AI agent (Claude, ChatGPT, etc.)
- Visual Studio (Windows) or XCode command line tools (MacOS) to {export games} <-- link that opens `https://shvlchck.github.io/SHVLCHCK_ENGN/docs/html/Exporting.html#what-you-need` in a browser

---

The game
--------

Title [textbox]
Subtitle [textbox]
Summary [textbox]
Description [textbox]
Author [textbox]
Version [textbox]
Filename [textbox] [From title button]
Location [textbox] [Choose] [Create] [Open]
Resources [drag and drop]
[Checkbox] Include engine intro
    [Checkbox] Use short intro
[Copy game generation prompt]
---
```

The Location textbox starts blank.

The Location `Choose` button is a folder icon, not text

The location `Create` and `Open` buttons are greyed out unless the `Location` textbox is a valid location.

If `Show engine intro` is checked, show the `Use short intro` checkbox.

If `Use short intro` is checked, show the `media\EngineIntroVideo\SHVLCHCK_ENGN-Intro-Short.mp4` when a game starts. Otherwise, if only `Show engine intro` is checked, show `media\EngineIntroVideo\SHVLCHCK_ENGN-Intro-Full.mp4`

The `Copy game generation prompt` button is greyed out until the `Location` has been successfully created.
