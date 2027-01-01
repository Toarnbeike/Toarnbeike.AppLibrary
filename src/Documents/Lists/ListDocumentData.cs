using Toarnbeike.AppLibrary.Documents;

namespace Toarnbeike.AppLibrary.Lists;

/// <summary>
/// Defines the title, rows and columns of a list document.
/// </summary>
public sealed record ListDocumentData<T>(
    string Title,
    IReadOnlyList<T> Items,
    IReadOnlyList<ListColumn<T>> Columns)
{
    public DocumentConfiguration Configuration { get; init; } =
        DocumentConfiguration.Default;
}
