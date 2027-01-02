❰ [Back to repository main page](../../README.md)

<div align="center">

  <img src="../../.github/logo/SHVLCHCK-Logo-Small.png" alt="SHVLCHCK">

  <h1>Shvlchck.Manuals</h1>

</div>

Read the manual once and share its pages with a [game menu](Shvlchck.Menus.md#manualmenu) or an [editor panel](Shvlchck.Panels.md#manualpanel). This library depends on [Core](Shvlchck.Core.md). The menu or panel owns the drawing resources.

| Type | What it does |
| --- | --- |
| [GameManual](#gamemanual) | The manual of a program, for a page inside it. |

## GameManual

[Source](../../src/Shvlchck.Manuals/GameManual.cs) · [AI guide](../man/AI-Guide.md#the-manual-inside-the-game)

The manual of a program, for a page inside it. Every manual is written once, as Markdown in `docs/man`, and this reads the same files as GitHub and the web page. Each main heading, a line with `##`, begins a page on the screen. Give it to a `ManualMenu` of `Shvlchck.Menus` in a game, or to a `ManualPanel` of `Shvlchck.Panels` in an editor.

| Member | Behavior |
| --- | --- |
| `IReadOnlyList<string> PageTitles { get; }` | Gets the titles of all pages on the screen, in their order. What stands before the first main heading of a file is a page of its own only when it has more than titles, such as a sentence or a picture. A title alone is on the page of the first main heading. |
| `static GameManual Open(GameData data)` | Opens the manual of a program: the one that the export put inside it, or `docs/man` while the program runs from its source. `data` — The program's data. Its `game.json` needs `"showsManual": true`. Returns the manual. `ShvlchckException` — Thrown when `game.json` does not say that the program shows its manual, when there is no manual, or when it has something that a page cannot show. Passing null for `data` throws `ArgumentNullException`. |
| `bool HasPage(string page)` | Says whether the manual has a page, such as in a test of a program that opens one by its name. `page` — The page as a link would name it from `README.md`, such as "Keys.md" or "Keys.md#mouse". Returns true when it is there. Passing null for `page` throws `ArgumentNullException`. |

Example from the AI guide

*Not compiled.*

```csharp
manual = GameManual.Open(data);
```

***

❰ [Back to the API reference](README.md)
