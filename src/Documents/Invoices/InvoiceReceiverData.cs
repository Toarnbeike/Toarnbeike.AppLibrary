using Toarnbeike.AppLibrary.Letters;
using Toarnbeike.AppLibrary.Letters.LetterSections;

namespace Toarnbeike.AppLibrary.Invoices;

/// <summary>
/// Contains receiver-specific invoice information.
/// </summary>
public sealed record InvoiceReceiverData(
    AddresseeData Addressee,
    string Greeting,
    IReadOnlyList<InvoiceLine> InvoiceLines)
    : ReceiverData(Addressee, Greeting);
