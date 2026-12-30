namespace Amiki.Desktop.Files;

/// <param name="OffLimits">Neither these nor anything inside them may be the secret folder.</param>
/// <param name="NotDirectly">Not these themselves, but a folder you make inside them is fine.</param>
public sealed record ProtectedPlaces(IReadOnlyList<string> OffLimits, IReadOnlyList<string> NotDirectly)
{
    public static ProtectedPlaces OnThisPc()
    {
        var home = Folder(Environment.SpecialFolder.UserProfile);
        return new(
            Known([
                Folder(Environment.SpecialFolder.Windows),
                Folder(Environment.SpecialFolder.ProgramFiles),
                Folder(Environment.SpecialFolder.ProgramFilesX86),
                Folder(Environment.SpecialFolder.CommonApplicationData),
                Path.Combine(home, "AppData"),
                Folder(Environment.SpecialFolder.ApplicationData),
                Folder(Environment.SpecialFolder.LocalApplicationData),
                // Synced folders would send copies of the files to the cloud.
                Environment.GetEnvironmentVariable("OneDrive"),
                Environment.GetEnvironmentVariable("OneDriveConsumer"),
                Environment.GetEnvironmentVariable("OneDriveCommercial"),
                Path.Combine(home, "source"),
                AppContext.BaseDirectory,
            ]),
            Known([
                home,
                Folder(Environment.SpecialFolder.Desktop),
                Folder(Environment.SpecialFolder.MyDocuments),
                Folder(Environment.SpecialFolder.MyPictures),
                Folder(Environment.SpecialFolder.MyMusic),
                Folder(Environment.SpecialFolder.MyVideos),
                Folder(Environment.SpecialFolder.CommonDocuments),
                KnownFolders.Downloads,
            ]));
    }

    private static string Folder(Environment.SpecialFolder folder) => Environment.GetFolderPath(folder);

    // Windows answers with an empty path for places this PC doesn't have.
    private static List<string> Known(IEnumerable<string?> paths) => [.. paths.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!)];
}
