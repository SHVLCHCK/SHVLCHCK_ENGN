// 261230_code
// 261230_documentation
using System.Runtime.InteropServices;

namespace Shvlchck.Videos.Decoders;

/// <summary>Stands for Dav1dContext, whose contents are private to dav1d.</summary>
internal struct Dav1dContext;

/// <summary>Dav1dSettings of dav1d 1.6. The engine changes only the first values, and dav1d fills in the rest.</summary>
[StructLayout(LayoutKind.Sequential, Size = WholeLength)]
internal struct Dav1dSettings
{
    /// <summary>More than the real one has, so that dav1d never writes behind it.</summary>
    private const int WholeLength = 512;

    /// <summary>How many threads decode, or 0 for as many as the computer can run at once.</summary>
    public int ThreadCount;

    /// <summary>How many pictures are decoded at the same time, or 0 to let dav1d choose.</summary>
    public int MostPicturesAtOnce;
}

/// <summary>Dav1dData: compressed bytes on their way into the decoder.</summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct Dav1dData
{
    public byte* Bytes;
    public nuint Length;
    public void* Owner;
    public Dav1dNotes Notes;
}

/// <summary>Dav1dDataProps: what goes through the decoder together with a picture.</summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct Dav1dNotes
{
    /// <summary>When the picture is shown. dav1d only passes it on.</summary>
    public long Start;

    public long Duration;
    public long Offset;
    public nuint Length;
    public void* UserData;
    public void* UserDataOwner;
}

/// <summary>Dav1dPixelLayout: how much smaller the two pictures with the colors are than the one with the brightness.</summary>
internal enum Dav1dLayout
{
    OnlyBrightness = 0,

    /// <summary>Half as wide and half as high, also called 4:2:0.</summary>
    HalfInBothDirections = 1,
}

/// <summary>Dav1dPicture of dav1d 1.6. The engine reads only the first values.</summary>
[StructLayout(LayoutKind.Sequential, Size = WholeLength)]
internal unsafe struct Dav1dPicture
{
    /// <summary>More than the real one has, so that dav1d never writes behind it.</summary>
    private const int WholeLength = 512;

    public void* SequenceHeader;
    public void* FrameHeader;
    public byte* Brightness;
    public byte* Blue;
    public byte* Red;

    /// <summary>How many bytes there are from one row of the brightness to the next.</summary>
    public nint BrightnessStride;

    /// <summary>The same for both pictures with the colors.</summary>
    public nint ColorStride;

    public int Width;
    public int Height;
    public Dav1dLayout Layout;
    public int BitsPerValue;
    public Dav1dNotes Notes;
}

/// <summary>The functions of dav1d, which turns AV1 into pictures.</summary>
internal static unsafe partial class Dav1d
{
    /// <summary>An export links this name into the program. See build/Shvlchck.Game.targets.</summary>
    public const string LibraryName = "dav1d";

    /// <summary>The version of the functions for which these declarations are, as major, minor and patch.</summary>
    /// <remarks>Within one major number, dav1d only adds functions, and never moves what is there.</remarks>
    public const int MajorVersion = 7;

    /// <summary>What a function returns when it first needs more data, or first has to give away a picture.</summary>
    public static readonly int TryAgain = OperatingSystem.IsWindows() ? -11 : -35;

    [LibraryImport(LibraryName, EntryPoint = "dav1d_version_api")]
    public static partial uint GetVersion();

    [LibraryImport(LibraryName, EntryPoint = "dav1d_default_settings")]
    public static partial void FillInSettings(Dav1dSettings* settings);

    [LibraryImport(LibraryName, EntryPoint = "dav1d_open")]
    public static partial int Open(Dav1dContext** context, Dav1dSettings* settings);

    /// <summary>Makes room for compressed bytes and gives the place where to write them, or null when the memory is full.</summary>
    [LibraryImport(LibraryName, EntryPoint = "dav1d_data_create")]
    public static partial byte* CreateData(Dav1dData* data, nuint length);

    [LibraryImport(LibraryName, EntryPoint = "dav1d_data_unref")]
    public static partial void ReleaseData(Dav1dData* data);

    [LibraryImport(LibraryName, EntryPoint = "dav1d_send_data")]
    public static partial int SendData(Dav1dContext* context, Dav1dData* data);

    [LibraryImport(LibraryName, EntryPoint = "dav1d_get_picture")]
    public static partial int GetPicture(Dav1dContext* context, Dav1dPicture* picture);

    [LibraryImport(LibraryName, EntryPoint = "dav1d_picture_unref")]
    public static partial void ReleasePicture(Dav1dPicture* picture);

    [LibraryImport(LibraryName, EntryPoint = "dav1d_close")]
    public static partial void Close(Dav1dContext** context);
}
