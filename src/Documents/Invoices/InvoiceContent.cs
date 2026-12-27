using Toarnbeike.AppLibrary.Documents;
using Toarnbeike.AppLibrary.Letters;

namespace Toarnbeike.AppLibrary.Invoices;

/// <summary>
/// Contains reusable content for invoices.
/// </summary>
public sealed record InvoiceContent(
    CorrespondenceData Information,
    IReadOnlyList<string> ContentBeforeInvoiceTable,
    IReadOnlyList<string> ContentAfterInvoiceTable,
    string TotalDescription = "Total")
{
    public DocumentConfiguration Configuration { get; init; } = DocumentConfiguration.Default;
}
