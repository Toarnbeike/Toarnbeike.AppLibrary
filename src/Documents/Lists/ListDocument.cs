using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Toarnbeike.AppLibrary.Documents;

namespace Toarnbeike.AppLibrary.Lists;

internal sealed class ListDocument<T>(
    ListDocumentData<T> data,
    DateOnly generatedDate)
    : DocumentBase(data.Configuration)
{
    protected override void ComposeContent(IContainer container)
    {
        container.Column(column =>
        {
            column.Item().ShowOnce().Element(ComposeTitle);
            column.Item().Table(ComposeTable);
        });
    }

    private void ComposeTitle(IContainer container)
    {
        container
            .PaddingBottom(10)
            .Row(row =>
            {
                row.RelativeItem()
                    .Text(data.Title)
                    .FontSize(18)
                    .Bold();

                row.AutoItem()
                    .AlignRight()
                    .Text(generatedDate.ToString("dd-MM-yyyy"));
            });
    }

    private void ComposeTable(TableDescriptor table)
    {
        table.ColumnsDefinition(columns =>
        {
            foreach (var column in data.Columns)
            {
                columns.ConstantColumn(column.WidthMillimetres, Unit.Millimetre);
            }
        });

        table.Header(header =>
        {
            foreach (var column in data.Columns)
            {
                header.Cell()
                    .Element(HeaderCellStyle)
                    .Text(column.Title)
                    .Bold();
            }
        });

        foreach (var item in data.Items)
        {
            foreach (var column in data.Columns)
            {
                table.Cell()
                    .Element(CellStyle)
                    .ShowEntire()
                    .Text(column.ValueSelector(item));
            }
        }
    }

    private static IContainer HeaderCellStyle(IContainer container) =>
        container
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Medium)
            .PaddingVertical(3)
            .PaddingHorizontal(2);

    private static IContainer CellStyle(IContainer container) =>
        container
            .BorderBottom(0.5f)
            .BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(3)
            .PaddingHorizontal(2);

    protected override void ComposeFooter(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem()
                .Text(generatedDate.ToString("dd-MM-yyyy"));

            row.RelativeItem()
                .AlignRight()
                .Text(text =>
                {
                    text.Span("Pagina ");
                    text.CurrentPageNumber();
                    text.Span(" van ");
                    text.TotalPages();
                });
        });
    }
}
