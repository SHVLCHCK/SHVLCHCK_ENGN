// 270101_code
// 261230_documentation
using Shvlchck.Cli;
using Shvlchck.Cli.Data;
using Shvlchck.Cli.Effects;
using Shvlchck.Cli.Export;
using Shvlchck.Cli.External;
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

using HttpClient httpClient = new();
VerifiedDownloader downloader = new(httpClient);
SetupCommand setup = new(new Sdl3Installer(downloader), Console.Out, Console.Error);

ProgramRunner programs = new();
CMakeFinder cmakeFinder = new(programs, Environment.GetEnvironmentVariable("PATH"));
Sdl3StaticBuilder sdl3Builder = new(downloader, cmakeFinder, programs, Console.Out);
VideoDecoderInstaller decoderInstaller = new(downloader, Console.Out);
VideoDecoderBuilder decoderBuilder = new(downloader, cmakeFinder, programs, Console.Out);
DecodersCommand decoders = new(decoderInstaller, decoderBuilder, ExportPlatform.ForThisComputer, Console.Out, Console.Error);
ExportCommand export = new(sdl3Builder, decoderInstaller, programs, ExportPlatform.ForThisComputer, Console.Out, Console.Error);

ShaderConverterBuilder converterBuilder = new(downloader, cmakeFinder, programs, Console.Out);
ShadersCommand shaders = new(
    converterBuilder, programs, ExportPlatform.ForThisComputer, Console.Out, Console.Error);

CheckCommand check = new(Console.Out, Console.Error);
PackCommand pack = new(Console.Out, Console.Error);
NewCommand newGame = new(Console.Out, Console.Error);
AddCommand add = new(Console.Out, Console.Error);
StandInsCommand standIns = new(Console.Out, Console.Error);
RunCommand run = new(programs, Console.Out, Console.Error);
SoundsCommand sounds = new(Console.Out, Console.Error);
FiguresCommand figures = new(Console.Out, Console.Error);
SongCommand song = new(Console.Out, Console.Error);
ComposeCommand compose = new(Console.Out, Console.Error);
EffectsCommand effects = new(Console.Out, Console.Error);
PicturesCommand pictures = new(Console.Out, Console.Error);
ManualCommand manual = new(Console.Out, Console.Error);
CommandLine commandLine = new(
    setup, newGame, add, standIns, run, check, pack, export, decoders, shaders, sounds, figures, song, compose, effects, pictures, manual, Console.Out, Console.Error);
return await commandLine.RunAsync(args);
