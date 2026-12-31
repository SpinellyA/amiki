namespace Amiki.Contracts.Desktop;

/// <summary>Deletes a category. Its tags become generic.</summary>
public sealed record DeleteCategoryRequest(string Category);
