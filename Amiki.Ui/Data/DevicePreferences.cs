namespace Amiki.Data;

/// <summary>
/// Small view choices remembered on this device only, like the Ideas layout or Money's
/// month/week view, so the phone and the second monitor can each keep their own. Falls back to
/// the default when storage isn't available.
/// </summary>
public sealed class DevicePreferences(IDeviceStorage storage)
{
    public TEnum Get<TEnum>(string key, TEnum fallback) where TEnum : struct, Enum
    {
        try { return Enum.TryParse<TEnum>(storage.Get(Key(key)), out var value) ? value : fallback; }
        catch { return fallback; }
    }

    public void Set<TEnum>(string key, TEnum value) where TEnum : struct, Enum
    {
        try { storage.Set(Key(key), value.ToString()); }
        catch { /* not remembered; nothing else breaks */ }
    }

    private static string Key(string key) => $"amiki.{key}";
}
