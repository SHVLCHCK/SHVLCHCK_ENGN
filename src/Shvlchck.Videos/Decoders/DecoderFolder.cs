// 261230_code
// 261230_documentation
using System.Reflection;
using System.Runtime.InteropServices;
using Shvlchck.Core;

namespace Shvlchck.Videos.Decoders;

/// <summary>Finds the libraries of the decoders while a game is being made. An exported game has them built in, and never uses this.</summary>
/// <remarks>
/// They are not beside the program as SDL3 is, because only a game with the engine's intro needs them, and most people who make games never
/// download them.
/// </remarks>
internal static class DecoderFolder
{
    private static readonly Lock Access = new();
    private static string? folder;

    /// <summary>Says where the libraries are. Call it before the first video is opened.</summary>
    /// <param name="path">The folder with the libraries for this system.</param>
    /// <exception cref="ShvlchckException">They are not there.</exception>
    public static void Use(string path)
    {
        foreach (string library in (string[])[Dav1d.LibraryName, Opus.LibraryName])
        {
            if (!File.Exists(GetLibraryPath(path, library)))
            {
                throw new ShvlchckException(
                    VideoErrorCodes.DecodersMissing,
                    $"The video decoders are not in '{path}'. Run the engine's command named decoders, which downloads them.");
            }
        }

        lock (Access)
        {
            if (folder is null)
            {
                NativeLibrary.SetDllImportResolver(typeof(DecoderFolder).Assembly, Load);
            }

            folder = path;
        }
    }

    /// <summary>Gives the path of a library, whose name is made a little differently on each system.</summary>
    internal static string GetLibraryPath(string folder, string library)
    {
        return Path.Combine(folder, OperatingSystem.IsWindows() ? $"{library}.dll" : $"lib{library}.dylib");
    }

    private static nint Load(string library, Assembly assembly, DllImportSearchPath? searchPath)
    {
        return NativeLibrary.Load(GetLibraryPath(folder!, library));
    }
}
