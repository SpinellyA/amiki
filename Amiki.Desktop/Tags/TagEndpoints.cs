using Amiki.Contracts.Desktop;
using Amiki.Desktop.Files;

namespace Amiki.Desktop.Tags;

/// <summary>
/// Tags and counters of files in the secret folder.
///   GET  /tags                 every category and tag
///   GET  /tags/search?query=   files that fit, from all folders (see TagBook.Search)
///   GET  /tags/file?path=      one file's tags and counter; the next three answer with the same
///   POST /tags/file/add
///   POST /tags/file/remove
///   POST /tags/file/count      one up, or one down
///   PUT  /tags/category        change what kind a tag is; the next three answer with everything too
///   POST /tags/delete
///   PUT  /categories           add one, or change its color
///   POST /categories/delete
/// </summary>
public static class TagEndpoints
{
    public static void MapTags(this WebApplication app)
    {
        app.MapGet("/tags", async (FolderTags tags) =>
        {
            var (book, problem) = await tags.ReadAsync();
            return book is null ? No(problem) : Results.Ok(book.Library());
        });

        app.MapGet("/tags/search", async (string query, Places places, FolderTags tags) =>
        {
            if (!places.TryGet(FilePlace.Secret, out var files, out var problem)) return No(problem);
            var (book, unreadable) = await tags.ReadAsync();
            if (book is null) return No(unreadable);
            var fits = book.Search(query);
            return Results.Ok(files.All().Where(f => fits(f.Path)).Select(f => f with { Marks = book.Of(f.Path) }));
        });

        app.MapGet("/tags/file", async (string path, FolderTags tags) =>
        {
            var (book, problem) = await tags.ReadAsync();
            return book is null ? No(problem) : Results.Ok(book.Of(path));
        });

        app.MapPost("/tags/file/add", (TagFileRequest request, Places places, FolderTags tags) =>
            MarkAsync(request.Path, places, tags, book => book.Add(request.Path, request.Tags)));

        app.MapPost("/tags/file/remove", (TagFileRequest request, Places places, FolderTags tags) =>
            MarkAsync(request.Path, places, tags, book => Done(() => book.Remove(request.Path, request.Tags))));

        app.MapPost("/tags/file/count", (CountFileRequest request, Places places, FolderTags tags) =>
            MarkAsync(request.Path, places, tags, book => Done(() => book.Count(request.Path, request.Up))));

        app.MapPut("/tags/category", (SetTagCategoryRequest request, FolderTags tags) =>
            ChangeAsync(tags, book => book.SetCategory(request.Tag, request.Category), book => book.Library()));

        app.MapPost("/tags/delete", (DeleteTagRequest request, FolderTags tags) =>
            ChangeAsync(tags, book => Done(() => book.DeleteTag(request.Tag)), book => book.Library()));

        app.MapPut("/categories", (TagCategory category, FolderTags tags) =>
            ChangeAsync(tags, book => book.SaveCategory(category), book => book.Library()));

        app.MapPost("/categories/delete", (DeleteCategoryRequest request, FolderTags tags) =>
            ChangeAsync(tags, book => book.DeleteCategory(request.Category), book => book.Library()));
    }

    private static async Task<IResult> MarkAsync(string path, Places places, FolderTags tags, Func<TagBook, string?> change)
    {
        if (!places.TryGet(FilePlace.Secret, out var files, out var problem)) return No(problem);
        return files.Has(path) ? await ChangeAsync(tags, change, book => book.Of(path)) : No("That file isn't there any more.");
    }

    /// <param name="answer">What to send back, taken from the tags as they've become.</param>
    private static async Task<IResult> ChangeAsync<T>(FolderTags tags, Func<TagBook, string?> change, Func<TagBook, T> answer)
    {
        T? now = default;
        var problem = await tags.ChangeAsync(book =>
        {
            var refused = change(book);
            now = answer(book);
            return refused;
        });
        return problem is null ? Results.Ok(now) : No(problem);
    }

    private static string? Done(Action change)
    {
        change();
        return null;
    }

    private static IResult No(string? problem) => Results.BadRequest(new DesktopProblem(problem!));
}
