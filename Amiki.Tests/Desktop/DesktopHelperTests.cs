using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using Amiki.Contracts.Desktop;
using Amiki.Desktop;
using Amiki.Desktop.Activity;
using Amiki.Desktop.Files;
using Amiki.Desktop.Settings;
using Amiki.Desktop.Thumbnails;
using Amiki.Desktop.Updates;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Amiki.Tests.Desktop;

/// <summary>The real helper on a spare port, working in a throwaway folder instead of your real Downloads.</summary>
public sealed class DesktopHelperTests : IAsyncLifetime
{
    private const string Amiki = "https://amiki.example";

    private readonly string _root = Path.Combine(Path.GetTempPath(), $"amiki-desktop-{Guid.NewGuid():N}");
    private readonly RecordingOpener _opener = new();
    private readonly FakeUpdateScript _update = new();
    private readonly FakeHistory _history = new();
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
            services.AddSingleton<IThumbnailMaker, FakeThumbnails>();
            services.AddSingleton<IUpdateScript>(_update);
            services.AddSingleton<IScreen, FakeScreen>();
            services.AddSingleton<IBrowserHistory>(_history);
            services.AddSingleton<IWindowState>(new FakeWindow { IsOpen = true });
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
        Assert.Equal(HttpStatusCode.OK, (await Client(origin: DesktopAddress.WindowOrigin).GetAsync("folder")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(code: "guess", origin: DesktopAddress.WindowOrigin).GetAsync("folder")).StatusCode);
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
        Assert.Equal(new SecretFolderStatus(Vault, null, 0, 0, new EncryptionStatus(EncryptionState.Off)), await Client().GetFromJsonAsync<SecretFolderStatus>("folder"));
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

        Assert.Equal(OpenedAs.InWindows, (await PostAsync<OpenedFile>("files/Downloads/open", new OpenFileRequest("photo.jpg"))).As);
        Assert.Equal(OpenedAs.ShownInFolder, (await PostAsync<OpenedFile>("files/Downloads/open", new OpenFileRequest("setup.exe"))).As);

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
    public async Task Encrypted_files_can_be_looked_at_moved_and_undone()
    {
        await ChooseVaultAsync();
        Assert.Equal(69, (await PostAsync<RecoveryKeyReply>("encryption", new PasswordRequest("correct horse"))).RecoveryKey.Length);
        Download("a.txt", "hello world");
        Download("report.docx", "doc");
        Download("setup.exe", "x");
        Assert.Equal(3, (await PostAsync<MoveFilesResult>("downloads/move", new MoveFilesRequest(["a.txt", "report.docx", "setup.exe"]))).Moved);
        Assert.Empty(Directory.GetFiles(DownloadsFolder));
        Assert.Empty(SecretFolder.Files(Vault));
        Assert.Equal(3, (await Client().GetFromJsonAsync<List<FolderEntry>>("files/Secret?path="))!.Count);
        Assert.Equal(FakeThumbnails.Jpeg, await Client().GetByteArrayAsync("files/Secret/thumbnail?path=a.txt"));

        Assert.Equal(OpenedAs.NotOpened, (await PostAsync<OpenedFile>("files/Secret/open", new OpenFileRequest("setup.exe"))).As);
        Assert.Equal(OpenedAs.TemporaryCopy, (await PostAsync<OpenedFile>("files/Secret/open", new OpenFileRequest("report.docx"))).As);
        var copy = Assert.Single(_opener.Opened);
        Assert.Equal("doc", await File.ReadAllTextAsync(copy));

        // The page gets it with a ticket instead of the code, but still only from your Amiki.
        var opened = await PostAsync<OpenedFile>("files/Secret/open", new OpenFileRequest("a.txt"));
        Assert.Equal("hello world", await Client(code: null).GetStringAsync(opened.View));
        var part = new HttpRequestMessage(HttpMethod.Get, opened.View) { Headers = { Range = new(6, 8) } };
        var answer = await Client(code: null).SendAsync(part);
        Assert.Equal((HttpStatusCode.PartialContent, "wor"), (answer.StatusCode, await answer.Content.ReadAsStringAsync()));
        Assert.Equal(HttpStatusCode.Forbidden, (await Client(code: null, origin: "https://evil.example").GetAsync(opened.View)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(code: null).GetAsync("view/guess")).StatusCode);

        Assert.Equal(3, (await PostAsync<MoveFilesResult>("downloads/undo")).Moved);
        Assert.Equal("hello world", await File.ReadAllTextAsync(Path.Combine(DownloadsFolder, "a.txt")));

        (await Client().PostAsync("encryption/lock", null)).EnsureSuccessStatusCode();
        Assert.False(File.Exists(copy));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(code: null).GetAsync(opened.View)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().GetAsync("files/Secret?path=")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().PostAsJsonAsync("downloads/move", new MoveFilesRequest(["a.txt"]))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().PostAsJsonAsync("encryption/unlock", new PasswordRequest("nope"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Client().PostAsJsonAsync("encryption/unlock", new PasswordRequest("correct horse"))).StatusCode);
    }

    [Fact]
    public async Task Undoing_a_move_leaves_an_older_identical_file_where_it_was()
    {
        await ChooseVaultAsync();
        await PostAsync<RecoveryKeyReply>("encryption", new PasswordRequest("correct horse"));
        Download("a.txt", "same");
        await PostAsync<MoveFilesResult>("downloads/move", new MoveFilesRequest(["a.txt"]));
        Download("a.txt", "same");
        await PostAsync<MoveFilesResult>("downloads/move", new MoveFilesRequest(["a.txt"]));

        await PostAsync<MoveFilesResult>("downloads/undo");

        Assert.Equal("a.txt", Assert.Single((await Client().GetFromJsonAsync<List<FolderEntry>>("files/Secret?path="))!).Name);
        Assert.True(File.Exists(Path.Combine(DownloadsFolder, "a.txt")));
    }

    [Fact]
    public async Task Taking_files_out_puts_them_in_downloads()
    {
        await ChooseVaultAsync();
        Directory.CreateDirectory(Path.Combine(Vault, "Trip"));
        await File.WriteAllTextAsync(Path.Combine(Vault, "Trip", "a.txt"), "a");
        Download("a.txt", "mine");

        var taken = await PostAsync<MoveFilesResult>("files/secret/take-out", new MoveFilesRequest(["Trip/a.txt", "../settings/settings.json"]));

        Assert.Equal(1, taken.Moved);
        Assert.Equal("a", await File.ReadAllTextAsync(Path.Combine(DownloadsFolder, "a (2).txt")));
        Assert.Equal("mine", await File.ReadAllTextAsync(Path.Combine(DownloadsFolder, "a.txt")));
    }

    [Fact]
    public async Task Files_get_tags_and_a_counter_and_are_found_by_them()
    {
        await ChooseVaultAsync();
        Directory.CreateDirectory(Path.Combine(Vault, "Trip"));
        await File.WriteAllTextAsync(Path.Combine(Vault, "Trip", "a.jpg"), "a");
        await File.WriteAllTextAsync(Path.Combine(Vault, "b.jpg"), "b");

        Assert.Equal(["genshin_impact"], (await PostAsync<FileMarks>("tags/file/add", new TagFileRequest("Trip/a.jpg", "genshin_impact"))).Tags);
        Assert.Equal(1, (await PostAsync<FileMarks>("tags/file/count", new CountFileRequest("b.jpg"))).Count);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().PostAsJsonAsync("tags/file/add", new TagFileRequest("../settings/settings.json", "x"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().PostAsJsonAsync("tags/file/add", new TagFileRequest("b.jpg", "-x"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(code: "guess").GetAsync("tags")).StatusCode);

        var found = Assert.Single((await Client().GetFromJsonAsync<List<FolderEntry>>("tags/search?query=genshin*"))!);
        Assert.Equal(("Trip/a.jpg", "genshin_impact"), (found.Path, Assert.Single(found.Marks!.Tags)));
        Assert.Equal(1, (await Client().GetFromJsonAsync<List<FolderEntry>>("files/Secret?path="))!.Single(e => !e.IsFolder).Marks!.Count);
        // The tags file is Amy's own: not counted, not listed.
        Assert.Equal(2, (await Client().GetFromJsonAsync<SecretFolderStatus>("folder"))!.Files);
    }

    [Fact]
    public async Task A_file_with_the_name_of_one_that_left_starts_without_its_tags()
    {
        await ChooseVaultAsync();
        await PostAsync<RecoveryKeyReply>("encryption", new PasswordRequest("correct horse"));
        Download("a.txt", "first");
        await PostAsync<MoveFilesResult>("downloads/move", new MoveFilesRequest(["a.txt"]));
        await PostAsync<FileMarks>("tags/file/add", new TagFileRequest("a.txt", "old"));

        await PostAsync<MoveFilesResult>("files/secret/take-out", new MoveFilesRequest(["a.txt"]));
        await PostAsync<MoveFilesResult>("downloads/move", new MoveFilesRequest(["a.txt"]));

        Assert.Empty((await Client().GetFromJsonAsync<FileMarks>("tags/file?path=a.txt"))!.Tags);
        (await Client().PostAsync("encryption/lock", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().GetAsync("tags")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().GetAsync("tags/search?query=old")).StatusCode);
    }

    [Fact]
    public async Task An_update_runs_once_and_says_when_it_didnt_work()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(code: "guess").PostAsync("update", null)).StatusCode);
        Assert.Equal(0, _update.Runs);
        var before = await Client().GetFromJsonAsync<AmyInfo>("about");
        Assert.Equal((DesktopVersion.Current, false), (before!.Version, before.Updating));

        (await Client().PostAsync("update", null)).EnsureSuccessStatusCode();
        (await Client().PostAsync("update", null)).EnsureSuccessStatusCode();
        Assert.Equal(1, _update.Runs);
        Assert.True(_update.ShowedWindow);
        Assert.True((await Client().GetFromJsonAsync<AmyInfo>("about"))!.Updating);

        _update.Fail("It didn't build.");
        Assert.Equal(before with { UpdateProblem = "It didn't build." }, await Client().GetFromJsonAsync<AmyInfo>("about"));
    }

    [Fact]
    public async Task An_amy_that_wasnt_installed_says_she_cant_update()
    {
        var script = new InstallerScript(new DesktopOptions(new Uri(Amiki), DownloadsFolder));
        Assert.Contains("install.ps1", await script.RunAsync(showWindow: false));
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

    [Fact]
    public async Task Activity_is_off_until_turned_on_and_can_be_sorted_hidden_and_deleted()
    {
        var yesterday = DateOnly.FromDateTime(DateTime.Today).AddDays(-1);
        var address = $"activity?from={yesterday:yyyy-MM-dd}&to={yesterday:yyyy-MM-dd}";
        var noon = new DateTimeOffset(yesterday.ToDateTime(new TimeOnly(12, 0)));
        _history.Made.Add(new("https://good.example/", "Good", noon, TimeSpan.FromMinutes(5)));
        _history.Made.Add(new("https://bad.example/", "Bad", noon.AddHours(1), TimeSpan.FromMinutes(5)));

        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(code: "guess").GetAsync(address)).StatusCode);
        var off = (await Client().GetFromJsonAsync<ActivityReport>(address))!;
        Assert.False(off.On);
        Assert.Empty(off.Items);

        await PutAsync("activity/on", new SetActivityRequest(true));
        await PutAsync("activity/kind", new SortActivityRequest("site:good.example", ActivityKind.Productive));
        await PutAsync("activity/rule", new PageRule("site:bad.example", " bad ", ActivityKind.Brainrot));
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().PutAsJsonAsync("activity/rule", new PageRule("site:bad.example", " ", ActivityKind.Brainrot))).StatusCode);
        var on = (await Client().GetFromJsonAsync<ActivityReport>(address))!;
        Assert.True(on.On);
        Assert.Equal(new ActivityDay(yesterday, new ActivityTime(Productive: 300, Brainrot: 300), Rough: true), Assert.Single(on.Days));

        await PutAsync("activity/never", new NeverRecordRequest("site:bad.example", "bad.example", true));
        var hidden = (await Client().GetFromJsonAsync<ActivityReport>(address))!;
        Assert.Equal("good.example", Assert.Single(hidden.Items).Name);
        Assert.Equal("bad.example", Assert.Single(hidden.Never).Name);

        (await Client().PostAsync("activity/delete", null)).EnsureSuccessStatusCode();
        await PutAsync("activity/on", new SetActivityRequest(true));
        Assert.Empty((await Client().GetFromJsonAsync<ActivityReport>(address))!.Items);
        Assert.Equal(HttpStatusCode.BadRequest, (await Client().GetAsync("activity?from=2020-01-01&to=2027-01-01")).StatusCode);
    }

    private async Task PutAsync(string path, object body) => (await Client().PutAsync(path, JsonContent.Create(body, body.GetType()))).EnsureSuccessStatusCode();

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
