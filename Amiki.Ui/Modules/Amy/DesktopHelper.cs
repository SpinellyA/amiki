using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Amiki.Contracts.Desktop;
using Amiki.Domain.Activity;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Amiki.Modules.Amy;

/// <summary>
/// Talks to Amy, the program on this same PC. It has its own HttpClient on purpose: nothing
/// about your files goes through Amiki's server, and Amy's private code is never sent there.
/// </summary>
public sealed class DesktopHelper(IJSRuntime js, IAmyConnection connection)
{
    // Moving big files to another drive can take a while.
    private readonly HttpClient _http = new() { BaseAddress = new Uri(DesktopAddress.Url), Timeout = Timeout.InfiniteTimeSpan };
    private Task<IJSObjectReference>? _script;

    /// <summary>Which Amy this is. No value from one that's too old to say.</summary>
    public Task<DesktopReply<AmyInfo>> AboutAsync() => SendAsync<AmyInfo>(HttpMethod.Get, "about");

    public Task<DesktopReply<object>> UpdateAsync() => SendAsync<object>(HttpMethod.Post, "update");

    public Task<DesktopReply<SecretFolderStatus>> FolderAsync() => SendAsync<SecretFolderStatus>(HttpMethod.Get, "folder");

    public Task<DesktopReply<SecretFolderStatus>> ChooseFolderAsync(string path) =>
        SendAsync<SecretFolderStatus>(HttpMethod.Put, "folder", new SetFolderRequest(path));

    public Task<DesktopReply<object>> OpenFolderAsync() => SendAsync<object>(HttpMethod.Post, "folder/open");

    public Task<DesktopReply<OpenedFile>> OpenRandomAsync() => SendAsync<OpenedFile>(HttpMethod.Post, "folder/open-random");

    public Task<DesktopReply<List<FolderEntry>>> ListAsync(FilePlace place, string path) =>
        SendAsync<List<FolderEntry>>(HttpMethod.Get, $"files/{place}?path={Uri.EscapeDataString(path)}");

    public Task<DesktopReply<OpenedFile>> OpenAsync(FilePlace place, string path, bool inWindows = false) =>
        SendAsync<OpenedFile>(HttpMethod.Post, $"files/{place}/open", new OpenFileRequest(path, inWindows));

    /// <summary>Every tag and category of the secret folder.</summary>
    public Task<DesktopReply<TagLibrary>> TagsAsync() => SendAsync<TagLibrary>(HttpMethod.Get, "tags");

    /// <param name="query">Tags with spaces between; "-tag" leaves files out, "gen*" is anything starting with gen.</param>
    public Task<DesktopReply<List<FolderEntry>>> SearchTagsAsync(string query) =>
        SendAsync<List<FolderEntry>>(HttpMethod.Get, $"tags/search?query={Uri.EscapeDataString(query)}");

    /// <summary>A file's tags and counter.</summary>
    public Task<DesktopReply<FileMarks>> MarksAsync(string path) => SendAsync<FileMarks>(HttpMethod.Get, $"tags/file?path={Uri.EscapeDataString(path)}");

    public Task<DesktopReply<FileMarks>> AddTagsAsync(string path, string tags) =>
        SendAsync<FileMarks>(HttpMethod.Post, "tags/file/add", new TagFileRequest(path, tags));

    public Task<DesktopReply<FileMarks>> RemoveTagsAsync(string path, string tags) =>
        SendAsync<FileMarks>(HttpMethod.Post, "tags/file/remove", new TagFileRequest(path, tags));

    public Task<DesktopReply<FileMarks>> CountAsync(string path, bool up = true) =>
        SendAsync<FileMarks>(HttpMethod.Post, "tags/file/count", new CountFileRequest(path, up));

    public Task<DesktopReply<TagLibrary>> SetTagCategoryAsync(string tag, string category) =>
        SendAsync<TagLibrary>(HttpMethod.Put, "tags/category", new SetTagCategoryRequest(tag, category));

    public Task<DesktopReply<TagLibrary>> DeleteTagAsync(string tag) => SendAsync<TagLibrary>(HttpMethod.Post, "tags/delete", new DeleteTagRequest(tag));

    /// <summary>Adds a category, or changes its color.</summary>
    public Task<DesktopReply<TagLibrary>> SaveCategoryAsync(TagCategory category) => SendAsync<TagLibrary>(HttpMethod.Put, "categories", category);

    public Task<DesktopReply<TagLibrary>> DeleteCategoryAsync(string category) =>
        SendAsync<TagLibrary>(HttpMethod.Post, "categories/delete", new DeleteCategoryRequest(category));

    public Task<DesktopReply<MoveFilesResult>> MoveAsync(IReadOnlyList<string> paths) =>
        SendAsync<MoveFilesResult>(HttpMethod.Post, "downloads/move", new MoveFilesRequest(paths));

    /// <summary>From the secret folder to Downloads.</summary>
    public Task<DesktopReply<MoveFilesResult>> TakeOutAsync(IReadOnlyList<string> paths) =>
        SendAsync<MoveFilesResult>(HttpMethod.Post, "files/secret/take-out", new MoveFilesRequest(paths));

    public Task<DesktopReply<RecoveryKeyReply>> TurnOnEncryptionAsync(string password) =>
        SendAsync<RecoveryKeyReply>(HttpMethod.Post, "encryption", new PasswordRequest(password));

    public Task<DesktopReply<object>> UnlockAsync(string password) =>
        SendAsync<object>(HttpMethod.Post, "encryption/unlock", new PasswordRequest(password));

    public Task<DesktopReply<object>> LockAsync() => SendAsync<object>(HttpMethod.Post, "encryption/lock");

    /// <param name="proof">The current password or the recovery key.</param>
    public Task<DesktopReply<object>> ChangePasswordAsync(string proof, string newPassword) =>
        SendAsync<object>(HttpMethod.Put, "encryption/password", new NewPasswordRequest(proof, newPassword));

    public Task<DesktopReply<RecoveryKeyReply>> ShowRecoveryKeyAsync(string password) =>
        SendAsync<RecoveryKeyReply>(HttpMethod.Post, "encryption/recovery-key", new PasswordRequest(password));

    public Task<DesktopReply<object>> StartEncryptionAsync(EncryptionWork work, int files) =>
        SendAsync<object>(HttpMethod.Post, "encryption/start", new StartEncryptionRequest(work, files));

    public Task<DesktopReply<object>> PauseEncryptionAsync() => SendAsync<object>(HttpMethod.Post, "encryption/pause");

    public Task<DesktopReply<EncryptionProgress>> EncryptionProgressAsync() => SendAsync<EncryptionProgress>(HttpMethod.Get, "encryption/progress");

    public Task<DesktopReply<ActivityReport>> ActivityAsync(DateOnly from, DateOnly to) =>
        SendAsync<ActivityReport>(HttpMethod.Get, $"activity?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

    /// <summary>The last month by name and minutes, without page titles.</summary>
    public Task<DesktopReply<List<SharedDay>>> ActivitySummaryAsync() => SendAsync<List<SharedDay>>(HttpMethod.Get, "activity/summary");

    /// <summary>You sorted, hid, deleted or switched something about activity here.</summary>
    public event Action? ActivityChanged;

    public Task<DesktopReply<object>> SetActivityAsync(bool on) => ChangeActivityAsync(HttpMethod.Put, "activity/on", new SetActivityRequest(on));

    public Task<DesktopReply<object>> SortActivityAsync(string key, ActivityKind kind) =>
        ChangeActivityAsync(HttpMethod.Put, "activity/kind", new SortActivityRequest(key, kind));

    /// <summary>Adds a rule or changes its kind. As Unsorted, removes it.</summary>
    public Task<DesktopReply<object>> SaveRuleAsync(PageRule rule) => ChangeActivityAsync(HttpMethod.Put, "activity/rule", rule);

    public Task<DesktopReply<object>> NeverRecordAsync(string key, string name, bool never) =>
        ChangeActivityAsync(HttpMethod.Put, "activity/never", new NeverRecordRequest(key, name, never));

    public Task<DesktopReply<object>> DeleteActivityAsync() => ChangeActivityAsync(HttpMethod.Post, "activity/delete");

    private async Task<DesktopReply<object>> ChangeActivityAsync(HttpMethod method, string path, object? body = null)
    {
        var reply = await SendAsync<object>(method, path, body);
        if (reply.Problem is null) ActivityChanged?.Invoke();
        return reply;
    }

    /// <param name="view">Where Amy said the file can be seen.</param>
    public async Task<string> ReadTextAsync(string view)
    {
        using var request = NewRequest(HttpMethod.Get, view);
        using var response = await _http.SendAsync(request);
        return await response.EnsureSuccessStatusCode().Content.ReadAsStringAsync();
    }

    /// <summary>Loads a file into the browser's memory and returns an address for it, to be forgotten after use.</summary>
    public async Task<string> LoadDocumentAsync(string view) => await (await ScriptAsync()).InvokeAsync<string>("loadDocument", DesktopAddress.Url + view);

    public async Task ForgetDocumentAsync(string document) => await (await ScriptAsync()).InvokeVoidAsync("forgetDocument", document);

    public Task<DesktopReply<MoveFilesResult>> UndoAsync() => SendAsync<MoveFilesResult>(HttpMethod.Post, "downloads/undo");

    /// <summary>Fills an img with the file's thumbnail once it's about to be seen.</summary>
    public async Task ShowThumbnailAsync(ElementReference img, FilePlace place, string path) =>
        await (await ScriptAsync()).InvokeVoidAsync("show", img,
            $"{DesktopAddress.Url}files/{place}/thumbnail?path={Uri.EscapeDataString(path)}", DesktopAddress.CodeHeader, await CodeAsync());

    public async Task ForgetThumbnailAsync(ElementReference img) => await (await ScriptAsync()).InvokeVoidAsync("forget", img);

    private async Task<string> CodeAsync() => await connection.CodeAsync() ?? "none";

    private Task<IJSObjectReference> ScriptAsync() => _script ??= js.InvokeAsync<IJSObjectReference>("import", "./_content/Amiki.Ui/js/amy.js").AsTask();

    // A browser says by itself which site is calling; her own window has to do it here.
    private HttpRequestMessage NewRequest(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        if (connection.InAmysWindow) request.Headers.Add("Origin", DesktopAddress.WindowOrigin);
        return request;
    }

    private async Task<DesktopReply<T>> SendAsync<T>(HttpMethod method, string path, object? body = null)
    {
        try
        {
            using var request = NewRequest(method, path);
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
