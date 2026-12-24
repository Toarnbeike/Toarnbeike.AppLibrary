using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Toarnbeike.AppLibrary.Documents;

namespace Toarnbeike.AppLibrary.Labels;

/// <summary>
/// QuestPdf document containing labels arranged in a grid.
/// </summary>
/// <param name="labels">The labels to include in the document.</param>
/// <param name="settings">The layout and page settings for the document.</param>
internal sealed class LabelDocument(IEnumerable<LabelData> labels, LabelDocumentConfiguration settings)
    : DocumentBase(settings)
{
    /// <inheritdoc />
    protected override void ComposeContent(IContainer container)
    {
        container
            .Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    for (var i = 0; i < settings.Columns; i++)
                        columns.ConstantColumn(
                            settings.LabelWidth,
                            Unit.Millimetre);
                });

                foreach (var label in labels.Select(label => label.PrintLayout))
                {
                    table.Cell()
                        .Height(settings.LabelHeight, Unit.Millimetre)
                        .Element(LayoutLabel)
                        .Text(label)
                        .FontSize(12);
                }
            });
    }

    /// <summary>
    /// Configures the appearance of a label.
    /// </summary>
    /// <param name="container">The container to configure.</param>
    /// <returns>The configured container.</returns>
    private static IContainer LayoutLabel(IContainer container)
    {
        return container
            .Padding(5, Unit.Millimetre)
            .AlignCenter()
            .AlignMiddle();
    }
}