using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Amiki.Contracts.Desktop;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Amiki.Modules.Amy;

/// <summary>
/// Talks to Amy, the program on this same PC. It has its own HttpClient on purpose: nothing
/// about your files goes through Amiki's server, and Amy's private code is never sent there.
/// </summary>
public sealed class DesktopHelper(IJSRuntime js)
{
    // Under "amiki.cache", which is wiped when you sign out or your session ends: whoever signs in
    // next in this browser doesn't inherit Amy.
    private const string CodeKey = "amiki.cache.desktop-code";

    // Moving big files to another drive can take a while.
    private readonly HttpClient _http = new() { BaseAddress = new Uri(DesktopAddress.Url), Timeout = Timeout.InfiniteTimeSpan };
    private Task<IJSObjectReference>? _thumbnails;

    public Task<DesktopReply<SecretFolderStatus>> FolderAsync() => SendAsync<SecretFolderStatus>(HttpMethod.Get, "folder");

    public Task<DesktopReply<SecretFolderStatus>> ChooseFolderAsync(string path) =>
        SendAsync<SecretFolderStatus>(HttpMethod.Put, "folder", new SetFolderRequest(path));

    public Task<DesktopReply<object>> OpenFolderAsync() => SendAsync<object>(HttpMethod.Post, "folder/open");

    public Task<DesktopReply<OpenedFile>> OpenRandomAsync() => SendAsync<OpenedFile>(HttpMethod.Post, "folder/open-random");

    public Task<DesktopReply<List<FolderEntry>>> ListAsync(FilePlace place, string path) =>
        SendAsync<List<FolderEntry>>(HttpMethod.Get, $"files/{place}?path={Uri.EscapeDataString(path)}");

    public Task<DesktopReply<OpenedFile>> OpenAsync(FilePlace place, string path) =>
        SendAsync<OpenedFile>(HttpMethod.Post, $"files/{place}/open", new OpenFileRequest(path));

    public Task<DesktopReply<MoveFilesResult>> MoveAsync(IReadOnlyList<string> paths) =>
        SendAsync<MoveFilesResult>(HttpMethod.Post, "downloads/move", new MoveFilesRequest(paths));

    public Task<DesktopReply<MoveFilesResult>> UndoAsync() => SendAsync<MoveFilesResult>(HttpMethod.Post, "downloads/undo");

    /// <summary>Fills an img with the file's thumbnail once it's about to be seen.</summary>
    public async Task ShowThumbnailAsync(ElementReference img, FilePlace place, string path) =>
        await (await ThumbnailsAsync()).InvokeVoidAsync("show", img,
            $"{DesktopAddress.Url}files/{place}/thumbnail?path={Uri.EscapeDataString(path)}", DesktopAddress.CodeHeader, await CodeAsync());

    public async Task ForgetThumbnailAsync(ElementReference img) => await (await ThumbnailsAsync()).InvokeVoidAsync("forget", img);

    /// <summary>Remembers Amy's code in this browser.</summary>
    public ValueTask PairAsync(string code) => js.InvokeVoidAsync("localStorage.setItem", CodeKey, code);

    private async Task<string> CodeAsync() => await js.InvokeAsync<string?>("localStorage.getItem", CodeKey) ?? "none";

    private Task<IJSObjectReference> ThumbnailsAsync() => _thumbnails ??= js.InvokeAsync<IJSObjectReference>("import", "./js/amy.js").AsTask();

    private async Task<DesktopReply<T>> SendAsync<T>(HttpMethod method, string path, object? body = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            request.Headers.Add(DesktopAddress.CodeHeader, await CodeAsync());
            if (body is not null) request.Content = JsonContent.Create(body, body.GetType());

            using var response = await _http.SendAsync(request);
            return response.StatusCode switch
            {
                HttpStatusCode.Unauthorized => new(default, "This browser isn't connected to Amy.", DesktopLink.NeedsCode),
                HttpStatusCode.NoContent => new(default),
                HttpStatusCode.OK => new(await response.Content.ReadFromJsonAsync<T>()),
                HttpStatusCode.BadRequest => new(default, (await response.Content.ReadFromJsonAsync<DesktopProblem>())?.Detail),
                _ => new(default, "Amy ran into a problem."),
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return new(default, "Amy isn't answering.", DesktopLink.NotFound);
        }
    }
}
