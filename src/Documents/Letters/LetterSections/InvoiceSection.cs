using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Toarnbeike.AppLibrary.Invoices;

namespace Toarnbeike.AppLibrary.Letters.LetterSections;

internal sealed class InvoiceSection(InvoiceLine[] invoiceLines, string totalDescription) : ILetterSection
{
    public void Compose(IContainer container)
    {
        container.Column(column => column.Item()
                .PaddingLeft(15)
                .PaddingBottom(25)
                .Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.ConstantColumn(50);
                    });
                    foreach (var regel in invoiceLines)
                    {
                        table.Cell().Element(CellStyle).Text(regel.Description).FontSize(11);
                        table.Cell().Element(CellStyle).Text(regel.Amount.ToString("C")).FontSize(11);
                    }

                    table.Cell().Element(CellStyle).Text(totalDescription).FontSize(11).Bold();
                    table.Cell().Element(CellStyle).Text(invoiceLines.Sum(regel => regel.Amount).ToString("C")).FontSize(11).Bold();
                }));
    }

    private static IContainer CellStyle(IContainer container) =>
        container
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(2);
}