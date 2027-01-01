using Toarnbeike.AppLibrary.Documents;

namespace Toarnbeike.AppLibrary.Lists;

/// <summary>
/// Provides convenience factories for typed list documents.
/// </summary>
public static class ListFactory
{
    /// <summary>
    /// Creates list document data with the default document configuration.
    /// </summary>
    public static ListDocumentData<T> Create<T>(
        string title,
        IReadOnlyList<T> items,
        IReadOnlyList<ListColumn<T>> columns) =>
        new(title, items, columns);

    /// <summary>
    /// Creates list document data with a custom document configuration.
    /// </summary>
    public static ListDocumentData<T> Create<T>(
        string title,
        IReadOnlyList<T> items,
        IReadOnlyList<ListColumn<T>> columns,
        DocumentConfiguration configuration) =>
        new(title, items, columns) { Configuration = configuration };

    /// <summary>
    /// Creates list document data with default landscape document configuration.
    /// </summary>
    public static ListDocumentData<T> CreateLandscape<T>(
        string title,
        IReadOnlyList<T> items,
        IReadOnlyList<ListColumn<T>> columns) =>
        new(title, items, columns)
        {
            Configuration = new DocumentConfiguration(DocumentMargin.LetterDefault, DocumentSize.A4_Landscape)
        };

    /// <summary>
    /// Creates a fixed-width list column.
    /// </summary>
    public static ListColumn<T> Column<T>(
        string title,
        float widthMillimetres,
        Func<T, string> valueSelector) =>
        new(title, widthMillimetres, valueSelector);
}
