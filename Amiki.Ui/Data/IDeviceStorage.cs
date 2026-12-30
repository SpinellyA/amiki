namespace Amiki.Data;

/// <summary>Small texts remembered on this device: in the browser, or in a file for Amy's window.</summary>
public interface IDeviceStorage
{
    string? Get(string key);
    void Set(string key, string value);
}
