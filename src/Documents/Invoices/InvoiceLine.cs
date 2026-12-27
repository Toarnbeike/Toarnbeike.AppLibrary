namespace Toarnbeike.AppLibrary.Invoices;

/// <summary>
/// Represents a line on an invoice.
/// </summary>
/// <param name="Description">The description of the billed item.</param>
/// <param name="Amount">The amount to bill.</param>
public sealed record InvoiceLine(string Description, decimal Amount);
