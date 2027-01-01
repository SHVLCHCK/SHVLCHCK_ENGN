// 270101_code
// 270101_documentation
namespace Shvlchck.Core.Data;

/// <summary>Reads data that a program has in memory, such as files that an editor has changed but not saved yet.</summary>
/// <param name="files">The contents of each file, by its name with / between folders.</param>
/// <param name="description">Where the files come from, for error messages, such as 'the new colors of red-house'.</param>
internal sealed class MemorySource(IReadOnlyDictionary<string, byte[]> files, string description) : IDataSource
{
    public IReadOnlyCollection<string> FileNames { get; } = [.. files.Keys.Order(StringComparer.Ordinal)];

    public byte[] Read(string name)
    {
        return files[name];
    }

    public string Describe(string name)
    {
        return $"{name} in {description}";
    }

    public void Dispose()
    {
        // Nothing is open.
    }
}
