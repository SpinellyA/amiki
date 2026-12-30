using Microsoft.JSInterop;

namespace Amiki.Data;

public sealed class BrowserStorage(IJSRuntime js) : IDeviceStorage
{
    public string? Get(string key) => ((IJSInProcessRuntime)js).Invoke<string?>("localStorage.getItem", key);

    public void Set(string key, string value) => ((IJSInProcessRuntime)js).InvokeVoid("localStorage.setItem", key, value);
}
