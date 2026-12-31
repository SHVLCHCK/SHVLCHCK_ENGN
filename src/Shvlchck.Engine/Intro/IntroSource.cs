// 261230_code
// 261230_documentation
using System.Reflection;
using Shvlchck.Core;
using Shvlchck.Videos.Decoders;

namespace Shvlchck.Engine.Intro;

/// <summary>Finds the video of the intro and the decoders for it.</summary>
/// <param name="name">What the video is called in messages.</param>
/// <param name="read">Reads the whole video. It throws an error when something is missing.</param>
internal sealed class IntroSource(string name, Func<byte[]> read)
{
    /// <summary>The name of the video inside an exported game. build/Shvlchck.Game.targets puts it there.</summary>
    internal const string ResourceName = "engine-intro.mp4";

    /// <summary>build/Shvlchck.Game.targets writes these two into a game that is being made.</summary>
    private const string VideoFolderKey = "EngineIntroFolder";

    private const string DecoderFolderKey = "VideoDecodersFolder";

    public string Name => name;

    /// <summary>Uses the video inside an exported game, which also has the decoders built in.</summary>
    public static IntroSource InExportedGame(Assembly program)
    {
        return new IntroSource(ResourceName, () =>
        {
            using Stream stream = program.GetManifestResourceStream(ResourceName)
                ?? throw new FileNotFoundException("The video is not in the program. Export the game again.");
            byte[] video = new byte[stream.Length];
            stream.ReadExactly(video);
            return video;
        });
    }

    /// <summary>Uses the video and the decoders in the folder of the engine, while a game is being made.</summary>
    public static IntroSource InEngineFolder(Assembly program, EngineIntroLength length)
    {
        string fileName = IntroVideoFile.GetName(length);

        return new IntroSource(fileName, () =>
        {
            DecoderFolder.Use(FindFolder(program, DecoderFolderKey));
            return File.ReadAllBytes(Path.Combine(FindFolder(program, VideoFolderKey), fileName));
        });
    }

    public byte[] Read()
    {
        return read();
    }

    private static string FindFolder(Assembly program, string key)
    {
        return program.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(attribute => attribute.Key == key)?.Value
            ?? throw new InvalidOperationException($"The program does not say where the engine is ({key}). Build it with the engine's own build files.");
    }
}
