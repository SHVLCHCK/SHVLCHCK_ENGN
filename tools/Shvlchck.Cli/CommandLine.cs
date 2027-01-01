// 270101_code
// 270101_documentation
using Shvlchck.Cli.Data;
using Shvlchck.Cli.Effects;
using Shvlchck.Cli.Export;
using Shvlchck.Cli.Figures;
using Shvlchck.Cli.Manuals;
using Shvlchck.Cli.New;
using Shvlchck.Cli.Pictures;
using Shvlchck.Cli.Places;
using Shvlchck.Cli.Run;
using Shvlchck.Cli.Setup;
using Shvlchck.Cli.Shaders;
using Shvlchck.Cli.Songs;
using Shvlchck.Cli.Sounds;
using Shvlchck.Cli.StandIns;
using Shvlchck.Cli.Videos;

namespace Shvlchck.Cli;

/// <summary>Finds the command that the user typed and runs it.</summary>
internal sealed class CommandLine(
    SetupCommand setup,
    NewCommand newGame,
    AddCommand add,
    StandInsCommand standIns,
    RunCommand run,
    CheckCommand check,
    PackCommand pack,
    ExportCommand export,
    DecodersCommand decoders,
    ShadersCommand shaders,
    SoundsCommand sounds,
    FiguresCommand figures,
    SongCommand song,
    ComposeCommand compose,
    EffectsCommand effects,
    PicturesCommand pictures,
    ManualCommand manual,
    TextWriter output,
    TextWriter errors)
{
    /// <summary>Comes before the folder in which an export puts its zip.</summary>
    private const string ToOption = "--to";

    private const string Usage = """
        Usage: dotnet run --project tools/Shvlchck.Cli -- <command>
        In the folder of a game outside the engine's: dotnet run --project engine -- <command>, with . as the <program>.

        Commands:
          setup              Download the version of SDL3 that the engine needs, and check it.
          check <program>    Read all of a program's data without starting it, and list every problem. <program> is the
                             folder that holds its project or its src folder, such as
                             games/Starter.
          new <Name> <folder>
                             Make a nearly empty game that works right away, with a title screen, settings, a manual, one
                             empty screen to play on, and tests. The name looks like this: StarCatch. Without <folder>, it is in
                             games/<Name> of the engine. With <folder>, an empty or new one outside the engine, the game is
                             there and never changes the engine.
                               --with <extras>        What it has from the start, such as --with music,best-times: music,
                                                      best-times and pictures (somebody from the library who walks around).
                               --like <corner>        Start from a corner of the old games/CommonGround, such as --like green:
                                                      green (seen from above, with waves of enemies), hillside (seen
                                                      from the side, with jumps), yard (a battle in turns), cellar (rooms
                                                      in 3D, a bag and a chest) or lane (a story with a quest, which has
                                                      all five).
          add                List the places of Common Ground, each with a sentence that says what is in it.
          add <place> <program>
                             Copy a place into a game with everything that it needs, such as fights/from-above. It is on
                             the title screen right away, and its tests pass. Without <program>, it goes into the game of the
                             folder that you are in. It never replaces a file by itself.
                               --replace              Get the original files of a place again, which loses your changes to them.
                               --needs                Only list what the place needs, and copy nothing.
          placeholders <program>
                             List the pictures and sounds of a game that only stand in for real ones, and the lines that use
                             them or that draw blocks. Without <program>, it looks at the game of the folder that you are in.
          swap <placeholder> <new> <program>
                             Put something real where a stand-in was, and change its name everywhere in the game. <new> is a
                             picture of the library, such as smith, or a file in the data folder of the game.
                               --replace              Replace files of the game that have the names of the new picture.
          run <program> <options>
                             Build a game and play it without a window, faster than real time. Prints the game's state,
                             and saves it with the screenshots in artifacts/runs. It needs --steps, --input or both:
                               --steps <number>       How many steps to play. Without it, as many as the input has.
                               --input <file>         What the player does: a script (.txt) or a recording (.json).
                               --seed <number>        What the random numbers follow from. 0 if it is not given.
                               --screenshots <steps>  After which steps to save a picture, such as 0,60,end.
                               --size <size>          The size of the pictures, such as 640x360.
                               --display-scale <number>  The size setting of the system in percent, such as 150.
                               --show-boxes           Show the boxes of the rules in the pictures, in games that have such a view.
                               --output <folder>      Where to save instead. Files there with the same names are replaced.
                             It returns 0 when all went well, 1 for a problem that is not in the game's code, such as a
                             data file, 2 for wrong options, 3 when the game's code failed or never finished, and 4 when
                             the game does not build.
          pack <program>     Check a program's data, and put it into one file in artifacts/pack. The export command
                             does this by itself.
          export <program>   Make a program that runs on its own, as a zip in its release folder, such as
                             games/Starter/release. Windows programs are exported on Windows, and Mac
                             programs on a Mac.
                               --to <folder>          Put the zip into this folder instead.
          decoders           Download the video decoders, and check them. Only a game with the engine's intro needs them,
                             and only for --intro, because the export command gets them by itself.
                               --build                Build them from their source instead, which takes a few minutes.
          sounds <program>   Make a game's simple sounds from the descriptions in its src/sounds folder. They become WAV
                             files in src/data/sounds. Run it again after changing a description.
          sounds <effect> <wav> <seconds>
                             Write the sound that a game would make while it plays into a WAV file, to listen to it.
                             <effect> is the file of an effect with a "sound", such as rain. Without <seconds>, a sound
                             that goes on has 20.
          figures <program>  Draw a game's figures with joints from the blocks in its src/figures folder. They become a
                             picture and a file in src/data/figures. Run it again after changing a block.
          song <file> <wav>  Play a project file of the Soundtrack Editor into a WAV file, to listen to it: the intro, and
                             then the loop twice. Without <wav>, it is saved in artifacts/songs.
          compose <file> <options>
                             Compose a song and save it as a project file of the Soundtrack Editor. The same options always
                             give the same song. <file> ends in .song for a game, or in .SHVLCHCK_SNDTRK_project for the editor.
                               --seed <number>        What the song follows from. 1 if it is not given.
                               --genre <name>         What is composed, such as Rock. Adventure if it is not given.
                               --style <name>         How it sounds, such as "Soft pads". Chiptune if it is not given.
                               --template <name>      A song for a purpose, such as "Boss fight", instead of the other three.
                               --replace              Replace the file if it exists. Without it, nothing is ever replaced.
          effects            List the special effects of the library in SFXEDTR, each with a sentence that says what it is.
          effects <effect> <program>
                             Copy an effect with its sounds into the data/effects folder of a game. It never replaces
                             another file, unless --replace is at the end.
          pictures <options> List the pictures of our games that a new game can use, each with a sentence that says what can be
                             seen, its style, its view and its size in pixels. Without options, it lists all of them:
                               --kind <kind>          person, animal, house, plant, fence, thing, ground or far-away.
                               --theme <theme>        Where it fits: village, farm, meadow, forest, burrow, cellar, indoors,
                                                      treasure or fight.
                               --style <style>        pixel-art, cartoon or realistic.
                               --view <view>          from-above, from-the-side or in-3d.
                               --reserved             List our main characters instead, which belong to our own stories.
          pictures <picture> <program>
                             Copy a picture with the files beside it into the data/pictures folder of a game, and say how the
                             game shows it. It never replaces another file by itself.
                               --replace              Replace files of the game that have the same names but are different.
                               --reserved             Copy one of our main characters, which belong to our own stories.
          manual <folder>    Make web pages from the manual in <folder>/docs/man, one for each .md file. They are in
                             <folder>/docs/html, and the engine's own manual is that of the folder . itself. In the engine's
                             repository this also makes docs/index.html, which links to all manuals.
          manual <folder> <file.html>
                             Make a single web page instead, with all pages and pictures of the manual inside.
          shaders            Convert the shaders in src/Shvlchck.Graphics/Shaders after changing one. Only on Windows.
          help               Show this text.
        """;

    public async Task<int> RunAsync(string[] arguments)
    {
        switch (arguments)
        {
            case ["setup"]:
                return await setup.RunAsync(AppContext.BaseDirectory);

            case ["new", string name, .. string[] words] when NewOptions.Read(words) is NewOptions options:
                return newGame.Run(AppContext.BaseDirectory, name, options.GameFolder, options.Corner, options.Extras);

            case ["add"]:
                return add.List(AppContext.BaseDirectory);

            case ["add", string place, AddCommand.NeedsOption]:
                return add.ShowNeeds(AppContext.BaseDirectory, place);

            case ["add", string place, AddCommand.ReplaceOption]:
                return add.Add(place, Environment.CurrentDirectory, canReplace: true);

            case ["add", string place]:
                return add.Add(place, Environment.CurrentDirectory, canReplace: false);

            case ["add", string place, string programPath] when !programPath.StartsWith('-'):
                return add.Add(place, programPath, canReplace: false);

            case ["add", string place, string programPath, AddCommand.ReplaceOption]:
                return add.Add(place, programPath, canReplace: true);

            case ["placeholders"]:
                return standIns.List(Environment.CurrentDirectory);

            case ["placeholders", string programPath]:
                return standIns.List(programPath);

            case ["swap", string oldName, string newName]:
                return standIns.Swap(oldName, newName, Environment.CurrentDirectory, canReplace: false);

            case ["swap", string oldName, string newName, AddCommand.ReplaceOption]:
                return standIns.Swap(oldName, newName, Environment.CurrentDirectory, canReplace: true);

            case ["swap", string oldName, string newName, string programPath] when !programPath.StartsWith('-'):
                return standIns.Swap(oldName, newName, programPath, canReplace: false);

            case ["swap", string oldName, string newName, string programPath, AddCommand.ReplaceOption]:
                return standIns.Swap(oldName, newName, programPath, canReplace: true);

            case ["run", string programPath, .. string[] options] when !programPath.StartsWith('-'):
                return await run.RunAsync(programPath, options);

            case ["check", string programPath]:
                return check.Run(programPath);

            case ["pack", string programPath]:
                return pack.Run(programPath);

            case ["export", string programPath]:
                return await export.RunAsync(programPath);

            case ["export", string programPath, ToOption, string zipFolder]:
                return await export.RunAsync(programPath, zipFolder);

            case ["decoders"]:
                return await decoders.RunAsync(AppContext.BaseDirectory, builds: false);

            case ["decoders", DecodersCommand.BuildOption]:
                return await decoders.RunAsync(AppContext.BaseDirectory, builds: true);

            case ["sounds", string programPath]:
                return sounds.Run(programPath);

            case ["sounds", string effectPath, string wavPath]:
                return sounds.WriteEffect(effectPath, wavPath);

            case ["sounds", string effectPath, string wavPath, string seconds]:
                return sounds.WriteEffect(effectPath, wavPath, seconds);

            case ["figures", string programPath]:
                return figures.Run(programPath);

            case ["song", string songPath]:
                return song.Run(AppContext.BaseDirectory, songPath);

            case ["song", string songPath, string wavPath]:
                return song.Run(AppContext.BaseDirectory, songPath, wavPath);

            case ["compose", string songPath, .. string[] options] when !songPath.StartsWith('-'):
                return compose.Run(songPath, options);

            case ["effects"]:
                return effects.List(AppContext.BaseDirectory);

            case ["effects", string effectName, string programPath]:
                return effects.Copy(AppContext.BaseDirectory, effectName, programPath, canReplace: false);

            case ["effects", string effectName, string programPath, EffectsCommand.ReplaceOption]:
                return effects.Copy(AppContext.BaseDirectory, effectName, programPath, canReplace: true);

            case ["pictures", string pictureName, string programPath, .. string[] options]
                when !pictureName.StartsWith('-') && !programPath.StartsWith('-'):
                return pictures.Copy(AppContext.BaseDirectory, pictureName, programPath, options);

            case ["pictures", .. string[] options]:
                return pictures.List(AppContext.BaseDirectory, options);

            case ["manual", string manualFolder]:
                return manual.WritePages(manualFolder);

            case ["manual", string manualFolder, string htmlPath]:
                return manual.WriteSingle(manualFolder, htmlPath);

            case ["shaders"]:
                return await shaders.RunAsync(AppContext.BaseDirectory);

            case ["help" or "--help" or "-h"]:
                output.WriteLine(Usage);
                return ExitCode.Success;

            default:
                errors.WriteLine(DescribeMistake(arguments));
                errors.WriteLine();
                errors.WriteLine(Usage);
                return ExitCode.WrongUsage;
        }
    }

    private static string DescribeMistake(string[] arguments)
    {
        return arguments switch
        {
            [] => "No command was given.",
            ["setup", ..] => "The setup command takes no arguments.",
            ["new", ..] => "The new command takes the game's name, such as StarCatch, and then a folder if the game should be outside the engine's. "
                + "With --like and the name of a corner at the end, such as --like green, it starts from that corner of games/CommonGround. "
                + "With --with and the names of extras, such as --with music,best-times, it has them from the start.",
            ["add", ..] => $"The add command takes the name of a place, such as fights/from-above, and then the game's folder if you are not in it. "
                + $"{AddCommand.ReplaceOption} or {AddCommand.NeedsOption} comes last.",
            ["placeholders", ..] => "The placeholders command takes the game's folder, or nothing when you are in it.",
            ["swap", ..] => "The swap command takes the name of a placeholder, and the name of a picture in the library or a file of the game. "
                + "The game's folder comes after them if you are not in it.",
            ["run", ..] => "The run command takes the program's folder first, and then its options.",
            ["check", ..] => "The check command takes one argument, the program's folder.",
            ["pack", ..] => "The pack command takes one argument, the program's folder.",
            ["export", ..] => "The export command takes the program's folder. For a zip somewhere else, add --to and a folder.",
            ["decoders", ..] => $"The decoders command takes no arguments, or {DecodersCommand.BuildOption}.",
            ["sounds", ..] => "The sounds command takes the program's folder, or the file of an effect, the WAV file to save and the seconds.",
            ["figures", ..] => "The figures command takes one argument, the program's folder.",
            ["song", ..] => "The song command takes the song's project file, and then the WAV file to save if you want to choose it.",
            ["compose", ..] => "The compose command takes the song's file first, and then its options.",
            ["effects", ..] => "The effects command takes nothing, or the name of an effect and the game's folder.",
            ["manual", ..] => "The manual command takes the folder that holds docs/man, and then the .html file to save if you want only one.",
            ["shaders", ..] => "The shaders command takes no arguments.",
            _ => $"'{arguments[0]}' is not a command.",
        };
    }
}
