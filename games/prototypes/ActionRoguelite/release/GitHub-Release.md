# Release ActionRoguelite on GitHub

This is the text for the [Releases page](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases), and how to publish it. The zips are not in the repository.

## Before

1. The code review is done and its fixes are in. The version for `main`, 27.1.0.0, is merged and pushed.
2. Export the game again, so that the download has the fixes. On Windows, in the folder of the repository:

   ```sh
   dotnet run --project tools/Shvlchck.Cli -- export games/prototypes/ActionRoguelite --to artifacts/release
   ```

   It makes `artifacts/release/ActionRoguelite.zip`. The same command on a Mac with Apple Silicon makes `artifacts/release/ActionRoguelite-macOS.zip`. It can be added to the release later.
3. Unpack the zip into an empty folder, start the game and play for a minute.

## Publish

1. Open [a new release](https://github.com/SHVLCHCK/SHVLCHCK_ENGN/releases/new).
2. **Choose a tag:** type `ActionRoguelite-1.0.0`, and choose **Create new tag on publish**. The target is `main`.
3. **Release title:** `ActionRoguelite 1.0.0`
4. Copy [the text](#the-text) into the large field. Leave out the line about the Mac if there is a zip for it.
5. Drag the zip, or both, onto the field for files, and wait until each one is there.
6. Leave **Set as a pre-release** off, and press **Publish release**.

## The text

```markdown
**A dungeon game with a village.** A heroine with a shovel goes down the well into tunnels that are different every night. She fights living clods of earth, rats, boars and toads, and chooses her way by the signs. What she brings home builds the village up again, and at the bottom waits the Landlord.

- Three kinds of tunnel, and 10,000 nights. The same number always gives the same night
- A shovel, a pickaxe and trowels, a roll, holes that she digs, and jars of bees, honey and thunder
- 20 upgrades, three to choose from after each fight
- A bag, a storage chest, and hats and boots that show on her
- Five buildings that rise in the village, and a story with a beginning and an end
- Keyboard and mouse, or a gamepad. All keys can be changed

**To play:** download `ActionRoguelite.zip` below, unpack all of it, and start `ActionRoguelite.exe`. Nothing has to be installed. The manual is in the game under **How to play**, and in the folder `docs`.

**It needs** 64-bit Windows 10 or newer and a graphics card with Direct3D 12. The program is not signed, so Windows can show a warning: choose **More info** and then **Run anyway**. A Mac version comes later.

Files that end with `Source code` are the whole engine, and not the game to play.

Made with the [SHVLCHCK engine](https://github.com/SHVLCHCK/SHVLCHCK_ENGN).
```
