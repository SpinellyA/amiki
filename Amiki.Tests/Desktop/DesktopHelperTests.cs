using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using Amiki.Contracts.Desktop;
using Amiki.Desktop;
using Amiki.Desktop.Files;
using Amiki.Desktop.Settings;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Amiki.Tests.Desktop;

/// <summary>The real helper on a spare port, working in a throwaway folder instead of your real Downloads.</summary>
public sealed class DesktopHelperTests : IAsyncLifetime
{
    private const string Amiki = "https://amiki.example";

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"amiki-desktop-{Guid.NewGuid():N}");
    private readonly RecordingOpener _opener = new();
    private WebApplication _app = null!;
    private DesktopSettingsFile _settings = null!;
    private int _port;

    private string DownloadsFolder => Path.Combine(_root, "Downloads");
    private string Vault => Path.Combine(_root, "Vault");

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(DownloadsFolder);
        _settings = new DesktopSettingsFile(Path.Combine(_root, "settings", "settings.json"));
        _port = FreePort();
        _app = DesktopHost.Build(new DesktopOptions(new Uri(Amiki), DownloadsFolder, _port), _settings, services =>
        {
            services.AddSingleton(new ProtectedPlaces([], [DownloadsFolder]));
            services.AddSingleton<IFileOpener>(_opener);
        });
        await _app.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _app.DisposeAsync();
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task Only_your_amiki_with_the_code_gets_an_answer()
    {
        Assert.Equal(HttpStatusCode.OK, (await Client().GetAsync("folder")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(code: "guess").GetAsync("folder")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(code: null).GetAsync("folder")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client(origin: "https://evil.example").GetAsync("folder")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client(origin: null).GetAsync("folder")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Client(host: "evil.example").GetAsync("folder")).StatusCode);
    }

    [Fact]
    public async Task Choosing_a_new_folder_creates_and_remembers_it()
    {
        await ChooseVaultAsync();

        Assert.True(File.Exists(Path.Combine(Vault, SecretFolder.MarkerName)));
        Assert.Equal(new SecretFolderStatus(Vault, null, 0, 0), await Client().GetFromJsonAsync<SecretFolderStatus>("folder"));
    }

    [Fact]
    public async Task A_folder_that_already_has_things_in_it_is_refused_and_left_alone()
    {
        Directory.CreateDirectory(Vault);
        await File.WriteAllTextAsync(Path.Combine(Vault, "thesis.docx"), "important");

        var response = await Client().PutAsJsonAsync("folder", new SetFolderRequest(Vault));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["thesis.docx"], Directory.GetFileSystemEntries(Vault).Select(Path.GetFileName));
    }

    [Fact]
    public async Task Without_its_marker_the_folder_isnt_touched()
    {
        await ChooseVaultAsync();
        Download("a.jpg", "a");
        File.Delete(Path.Combine(Vault, SecretFolder.MarkerName));

        var response = await Client().PostAsJsonAsync("downloads/move", new MoveFilesRequest(["a.jpg"]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(File.Exists(Path.Combine(DownloadsFolder, "a.jpg")));
    }

    [Fact]
    public async Task Files_move_without_replacing_anything_and_undo_puts_them_back()
    {
        await ChooseVaultAsync();
        await File.WriteAllTextAsync(Path.Combine(Vault, "a.jpg"), "old");
        Download("a.jpg", "new");
        Download("b.pdf", "b");

        var moved = await PostAsync<MoveFilesResult>("downloads/move", new MoveFilesRequest(["a.jpg", "b.pdf", "gone.txt"]));

        Assert.Equal(2, moved.Moved);
        Assert.Single(moved.Problems);
        Assert.Equal("old", await File.ReadAllTextAsync(Path.Combine(Vault, "a.jpg")));
        Assert.Equal("new", await File.ReadAllTextAsync(Path.Combine(Vault, "a (2).jpg")));
        Assert.Empty(Directory.GetFiles(DownloadsFolder));

        Assert.Equal(2, (await PostAsync<MoveFilesResult>("downloads/undo")).Moved);
        Assert.Equal("new", await File.ReadAllTextAsync(Path.Combine(DownloadsFolder, "a.jpg")));
        Assert.Equal("old", await File.ReadAllTextAsync(Path.Combine(Vault, "a.jpg")));
        Assert.Equal(0, (await PostAsync<MoveFilesResult>("downloads/undo")).Moved);
    }

    [Fact]
    public async Task A_path_leading_outside_downloads_moves_nothing()
    {
        await ChooseVaultAsync();
        var outside = Path.Combine(_root, "outside.txt");
        await File.WriteAllTextAsync(outside, "mine");

        var moved = await PostAsync<MoveFilesResult>("downloads/move", new MoveFilesRequest(["../outside.txt", outside]));

        Assert.Equal(0, moved.Moved);
        Assert.True(File.Exists(outside));
    }

    [Fact]
    public async Task Both_places_can_be_looked_through_and_nowhere_else()
    {
        await ChooseVaultAsync();
        Directory.CreateDirectory(Path.Combine(DownloadsFolder, "Class"));
        await File.WriteAllTextAsync(Path.Combine(DownloadsFolder, "Class", "week 1.pdf"), "x");

        var files = await Client().GetFromJsonAsync<List<FolderEntry>>("files/Downloads?path=Class");

        Assert.Equal("Class/week 1.pdf", Assert.Single(files!).Path);
        Assert.Empty((await Client().GetFromJsonAsync<List<FolderEntry>>("files/Secret?path="))!);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().GetAsync("files/Downloads?path=..")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().GetAsync("files/Windows?path=")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(code: "guess").GetAsync("files/Downloads/thumbnail?path=Class/week 1.pdf")).StatusCode);
    }

    [Fact]
    public async Task Opening_a_program_only_shows_where_it_is()
    {
        Download("photo.jpg", "x");
        Download("setup.exe", "x");

        Assert.False((await PostAsync<OpenedFile>("files/Downloads/open", new OpenFileRequest("photo.jpg"))).OnlyShown);
        Assert.True((await PostAsync<OpenedFile>("files/Downloads/open", new OpenFileRequest("setup.exe"))).OnlyShown);

        Assert.Equal([Path.Combine(DownloadsFolder, "photo.jpg")], _opener.Opened);
        Assert.Equal([Path.Combine(DownloadsFolder, "setup.exe")], _opener.Shown);
    }
    [Fact]
    public async Task A_random_file_is_something_to_look_at_never_a_program()
    {
        await ChooseVaultAsync();
        foreach (var name in new[] { "setup.exe", "run.bat", "page.html", "go.lnk" }) await File.WriteAllTextAsync(Path.Combine(Vault, name), "x");
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().PostAsync("folder/open-random", null)).StatusCode);

        Directory.CreateDirectory(Path.Combine(Vault, "Trip"));
        await File.WriteAllTextAsync(Path.Combine(Vault, "Trip", "beach.jpg"), "x");

        Assert.Equal("beach.jpg", (await PostAsync<OpenedFile>("folder/open-random")).Name);
        Assert.Equal([Path.Combine(Vault, "Trip", "beach.jpg")], _opener.Opened);
    }

    [Fact]
    public async Task Opening_the_folder_needs_one_to_be_chosen()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().PostAsync("folder/open", null)).StatusCode);
        await ChooseVaultAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await Client().PostAsync("folder/open", null)).StatusCode);
        Assert.Equal([Vault], _opener.Opened);
    }

    [Fact]
    public void The_code_and_folder_survive_a_restart()
    {
        var path = Path.Combine(_root, "again.json");
        var id = Guid.NewGuid();
        var first = new DesktopSettingsFile(path);
        first.SetFolder(Vault, id);

        Assert.Equal(first.Read(), new DesktopSettingsFile(path).Read());
        Assert.Equal(64, first.Read().Code.Length);
    }

    private async Task ChooseVaultAsync() =>
        (await Client().PutAsJsonAsync("folder", new SetFolderRequest(Vault))).EnsureSuccessStatusCode();

    private void Download(string name, string text) => File.WriteAllText(Path.Combine(DownloadsFolder, name), text);

    private async Task<T> PostAsync<T>(string path, object? body = null)
    {
        var response = await Client().PostAsync(path, body is null ? null : JsonContent.Create(body, body.GetType()));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private HttpClient Client() => Client(_settings.Read().Code);

    private HttpClient Client(string? code = "", string? origin = Amiki, string? host = null)
    {
        var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{_port}/") };
        if (code is not null) client.DefaultRequestHeaders.Add(DesktopAddress.CodeHeader, code.Length == 0 ? _settings.Read().Code : code);
        if (origin is not null) client.DefaultRequestHeaders.Add("Origin", origin);
        if (host is not null) client.DefaultRequestHeaders.Host = host;
        return client;
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
