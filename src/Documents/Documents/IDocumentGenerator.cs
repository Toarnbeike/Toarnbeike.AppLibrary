using Toarnbeike.AppLibrary.Labels;
using Toarnbeike.AppLibrary.Invoices;
using Toarnbeike.AppLibrary.Lists;
using Toarnbeike.AppLibrary.Letters;
using Toarnbeike.Results;

namespace Toarnbeike.AppLibrary.Documents;

/// <summary>
/// Generates printable documents without exposing the underlying PDF library.
/// </summary>
public interface IDocumentGenerator
{
    /// <summary>
    /// Generates one PDF containing a dynamic table.
    /// </summary>
    Task<Result<FileInfo>> PrintList<T>(
        ListDocumentData<T> data,
        string fullPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates one PDF containing the requested labels.
    /// </summary>
    Task<Result<FileInfo>> PrintLabels(
        LabelDocumentData data,
        string fullPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates one PDF containing a letter.
    /// </summary>
    Task<Result<FileInfo>> PrintLetter(
        LetterContent content,
        ReceiverData receiver,
        string fullPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates one PDF containing multiple letters.
    /// </summary>
    Task<Result<FileInfo>> PrintLetters(
        LetterContent content,
        IReadOnlyList<ReceiverData> receivers,
        string fullPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates one PDF containing an invoice.
    /// </summary>
    Task<Result<FileInfo>> PrintInvoice(
        InvoiceContent content,
        InvoiceReceiverData receiver,
        string fullPath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates one PDF containing multiple invoices.
    /// </summary>
    Task<Result<FileInfo>> PrintInvoices(
        InvoiceContent content,
        IReadOnlyList<InvoiceReceiverData> receivers,
        string fullPath,
        CancellationToken cancellationToken = default);
}
