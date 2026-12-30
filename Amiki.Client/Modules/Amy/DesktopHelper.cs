using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Amiki.Contracts.Desktop;
using Microsoft.JSInterop;

namespace Amiki.Modules.Amy;

/// <summary>
/// Talks to the desktop helper on this same PC. It has its own HttpClient on purpose: nothing
/// about your files goes through Amiki's server, and the helper's code is never sent there.
/// </summary>
public sealed class DesktopHelper(IJSRuntime js)
{
    private const string CodeKey = "amiki.desktop.code";

    // Moving big files to another drive can take a while.
    private readonly HttpClient _http = new() { BaseAddress = new Uri(DesktopAddress.Url), Timeout = Timeout.InfiniteTimeSpan };

    public Task<DesktopReply<SecretFolderStatus>> FolderAsync() => SendAsync<SecretFolderStatus>(HttpMethod.Get, "folder");

    public Task<DesktopReply<SecretFolderStatus>> ChooseFolderAsync(string path) =>
        SendAsync<SecretFolderStatus>(HttpMethod.Put, "folder", new SetFolderRequest(path));

    public Task<DesktopReply<object>> OpenFolderAsync() => SendAsync<object>(HttpMethod.Post, "folder/open");

    public Task<DesktopReply<OpenedFile>> OpenRandomAsync() => SendAsync<OpenedFile>(HttpMethod.Post, "folder/open-random");

    public Task<DesktopReply<List<DownloadedFile>>> DownloadsAsync() => SendAsync<List<DownloadedFile>>(HttpMethod.Get, "downloads");

    public Task<DesktopReply<MoveFilesResult>> MoveAsync(IReadOnlyList<string> names) =>
        SendAsync<MoveFilesResult>(HttpMethod.Post, "downloads/move", new MoveFilesRequest(names));

    public Task<DesktopReply<MoveFilesResult>> UndoAsync() => SendAsync<MoveFilesResult>(HttpMethod.Post, "downloads/undo");

    /// <summary>Remembers the helper's code in this browser.</summary>
    public ValueTask PairAsync(string code) => js.InvokeVoidAsync("localStorage.setItem", CodeKey, code);

    private async Task<DesktopReply<T>> SendAsync<T>(HttpMethod method, string path, object? body = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Add(DesktopAddress.CodeHeader, await js.InvokeAsync<string?>("localStorage.getItem", CodeKey) ?? "none");
            if (body is not null) request.Content = JsonContent.Create(body, body.GetType());

            using var response = await _http.SendAsync(request);
            return response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => new(default, "This browser isn't connected to the helper.", DesktopLink.NeedsCode),
                HttpStatusCode.NoContent => new(default),
                HttpStatusCode.OK => new(await response.Content.ReadFromJsonAsync<T>()),
                HttpStatusCode.BadRequest => new(default, (await response.Content.ReadFromJsonAsync<DesktopProblem>())?.Detail),
                _ => new(default, "The helper ran into a problem."),
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return new(default, "The helper isn't answering.", DesktopLink.NotFound);
        }
    }
}
