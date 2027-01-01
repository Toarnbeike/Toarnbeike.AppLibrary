using Toarnbeike.AppLibrary.Documents;
using Toarnbeike.AppLibrary.Letters;
using Toarnbeike.AppLibrary.Letters.LetterSections;

namespace Toarnbeike.AppLibrary.Invoices;

/// <summary>
/// Provides convenience factories for invoice data.
/// </summary>
public static class Invoice
{
    /// <summary>
    /// Creates reusable invoice content with the default total description and document configuration.
    /// </summary>
    public static InvoiceContent Content(
        CorrespondenceData information,
        IReadOnlyList<string> beforeTable,
        IReadOnlyList<string> afterTable) =>
        new(information, beforeTable, afterTable);

    /// <summary>
    /// Creates reusable invoice content with a custom total description and default configuration.
    /// </summary>
    public static InvoiceContent Content(
        CorrespondenceData information,
        IReadOnlyList<string> beforeTable,
        IReadOnlyList<string> afterTable,
        string totalDescription) =>
        new(information, beforeTable, afterTable, totalDescription);

    /// <summary>
    /// Creates reusable invoice content with a custom total description and configuration.
    /// </summary>
    public static InvoiceContent Content(
        CorrespondenceData information,
        IReadOnlyList<string> beforeTable,
        IReadOnlyList<string> afterTable,
        string totalDescription,
        DocumentConfiguration configuration) =>
        new(information, beforeTable, afterTable, totalDescription)
        {
            Configuration = configuration
        };

    /// <summary>
    /// Creates receiver-specific invoice data.
    /// </summary>
    public static InvoiceReceiverData Receiver(
        AddresseeData addressee,
        string greeting,
        IReadOnlyList<InvoiceLine> lines) =>
        new(addressee, greeting, lines);

    /// <summary>
    /// Creates an invoice line.
    /// </summary>
    public static InvoiceLine Line(string description, decimal amount) =>
        new(description, amount);
}
