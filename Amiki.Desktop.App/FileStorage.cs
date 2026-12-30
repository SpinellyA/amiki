using System.IO;
using System.Text.Json;
using Amiki.Data;

namespace Amiki.Desktop.App;

/// <summary>Remembers the window's small choices, like its theme, in a file next to Amy's settings.</summary>
public sealed class FileStorage(string path) : IDeviceStorage
{
    private readonly Dictionary<string, string> _values = Read(path);

    public string? Get(string key) => _values.GetValueOrDefault(key);

    public void Set(string key, string value)
    {
        _values[key] = value;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(_values));
    }

    private static Dictionary<string, string> Read(string path)
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? []; }
        catch (Exception ex) when (ex is IOException or JsonException) { return []; }
    }
}
