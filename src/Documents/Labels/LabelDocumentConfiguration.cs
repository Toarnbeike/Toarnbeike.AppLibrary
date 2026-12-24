using Toarnbeike.AppLibrary.Documents;

namespace Toarnbeike.AppLibrary.Labels;

/// <summary>
/// Configuration settings for a label document, including the number of rows and columns, margins, and page size.
/// </summary>
/// <param name="Rows">The number of rows of labels on the page.</param>
/// <param name="Columns">The number of columns of labels on the page.</param>
/// <param name="Margin">The margins around the labels.</param>
/// <param name="Size">The size of the document.</param>
public sealed record LabelDocumentConfiguration(int Rows, int Columns, DocumentMargin Margin, DocumentSize Size)
    : DocumentConfiguration(Margin, Size)
{
    /// <summary>
    /// Instance of the default label configuration (8x3 with 3mm left and right margin on a portrait A4 paper.
    /// </summary>
    public new static LabelDocumentConfiguration Default => new(8,3, DocumentMargin.LabelDefault, DocumentSize.A4_Portrait);

    /// <summary>
    /// The height of each label.
    /// </summary>
    internal float LabelHeight => (Size.Height - Margin.Top - Margin.Bottom) / Rows;

    /// <summary>
    /// The width of each label.
    /// </summary>
    internal float LabelWidth => (Size.Width - Margin.Left - Margin.Right) / Columns;
}