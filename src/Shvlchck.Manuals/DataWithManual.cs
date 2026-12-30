// 261229_code
// 261229_documentation
using Shvlchck.Core;
using Shvlchck.Core.Data;

namespace Shvlchck.Manuals;

/// <summary>The data of a program together with the files of its manual, from which the export makes one pack.</summary>
/// <param name="data">The data. This disposes it.</param>
/// <param name="manual">The files of <see cref="PackedManual.CreateFiles"/>.</param>
internal sealed class DataWithManual(IDataSource data, IReadOnlyDictionary<string, byte[]> manual) : IDataSource
{
    public IReadOnlyCollection<string> FileNames { get; } = [.. data.FileNames, .. manual.Keys];

    public byte[] Read(string name)
    {
        return manual.TryGetValue(name, out byte[]? content) ? content : data.Read(name);
    }

    public string Describe(string name)
    {
        return data.Describe(name);
    }

    public void Dispose()
    {
        data.Dispose();
    }
}
