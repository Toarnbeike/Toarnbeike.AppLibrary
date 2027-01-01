using QuestPDF;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Toarnbeike.AppLibrary.Invoices;
using Toarnbeike.AppLibrary.Labels;
using Toarnbeike.AppLibrary.Lists;
using Toarnbeike.AppLibrary.Letters;
using Toarnbeike.AppLibrary.Services;
using Toarnbeike.Results;

namespace Toarnbeike.AppLibrary.Documents;

/// <summary>
/// Identifies the QuestPDF license applicable to the host application.
/// </summary>
public enum QuestPdfLicense
{
    Evaluation,
    Community,
    Professional,
    Enterprise
}

/// <summary>
/// QuestPDF implementation of <see cref="IDocumentGenerator"/>.
/// </summary>
internal sealed class QuestPdfDocumentGenerator : IDocumentGenerator
{
    private readonly IDateTimeProvider _dateTimeProvider;

    /// <summary>
    /// Creates a generator for the QuestPDF license used by the host application.
    /// </summary>
    internal QuestPdfDocumentGenerator(
        QuestPdfLicense license,
        IDateTimeProvider dateTimeProvider)
    {
        this._dateTimeProvider = dateTimeProvider
            ?? throw new ArgumentNullException(nameof(dateTimeProvider));

        Settings.License = GetLicenseType(license);
    }

    internal static LicenseType GetLicenseType(QuestPdfLicense license) =>
        license switch
        {
            QuestPdfLicense.Evaluation => LicenseType.Evaluation,
            QuestPdfLicense.Community => LicenseType.Community,
            QuestPdfLicense.Professional => LicenseType.Professional,
            QuestPdfLicense.Enterprise => LicenseType.Enterprise,
            _ => throw new ArgumentOutOfRangeException(nameof(license), license, "Unknown QuestPDF license.")
        };

    /// <inheritdoc />
    public Task<Result<FileInfo>> PrintList<T>(
        ListDocumentData<T> data,
        string fullPath,
        CancellationToken cancellationToken = default) =>
        GenerateFile(
            () =>
            {
                ArgumentNullException.ThrowIfNull(data);
                ArgumentNullException.ThrowIfNull(data.Items);
                ArgumentNullException.ThrowIfNull(data.Columns);
                ValidateConfiguration(data.Configuration);
                ValidateListColumns(data);
                return new ListDocument<T>(data, _dateTimeProvider.Today);
            },
            fullPath,
            cancellationToken);

    /// <inheritdoc />
    public Task<Result<FileInfo>> PrintLabels(
        LabelDocumentData data,
        string fullPath,
        CancellationToken cancellationToken = default) =>
        GenerateFile(
            () =>
            {
                ArgumentNullException.ThrowIfNull(data);
                ValidateConfiguration(data.Configuration);
                ValidateLabelConfiguration(data.Configuration);
                ArgumentNullException.ThrowIfNull(data.Labels);
                return new LabelDocument(data.Labels, data.Configuration);
            },
            fullPath,
            cancellationToken);

    /// <inheritdoc />
    public Task<Result<FileInfo>> PrintLetter(
        LetterContent content,
        ReceiverData receiver,
        string fullPath,
        CancellationToken cancellationToken = default) =>
        GenerateFile(
            () =>
            {
                var document = CreateLetterDocument(content, receiver);
                ValidateConfiguration(content.Configuration);
                return document;
            },
            fullPath,
            cancellationToken);

    /// <inheritdoc />
    public Task<Result<FileInfo>> PrintLetters(
        LetterContent content,
        IReadOnlyList<ReceiverData> receivers,
        string fullPath,
        CancellationToken cancellationToken = default)
        => GenerateFile(
            () =>
            {
                ArgumentNullException.ThrowIfNull(content);
                ArgumentNullException.ThrowIfNull(receivers);
                ValidateConfiguration(content.Configuration);

                var documents = receivers
                    .Select(receiver => CreateLetterDocument(content, receiver))
                    .ToArray();

                EnsureDocumentsExist(documents, nameof(receivers));
                return documents;
            },
            fullPath,
            cancellationToken);

    /// <inheritdoc />
    public Task<Result<FileInfo>> PrintInvoice(
        InvoiceContent content,
        InvoiceReceiverData receiver,
        string fullPath,
        CancellationToken cancellationToken = default) =>
        GenerateFile(
            () =>
            {
                var document = CreateInvoiceDocument(content, receiver);
                ValidateConfiguration(content.Configuration);
                return document;
            },
            fullPath,
            cancellationToken);

    /// <inheritdoc />
    public Task<Result<FileInfo>> PrintInvoices(
        InvoiceContent content,
        IReadOnlyList<InvoiceReceiverData> receivers,
        string fullPath,
        CancellationToken cancellationToken = default)
        => GenerateFile(
            () =>
            {
                ArgumentNullException.ThrowIfNull(content);
                ArgumentNullException.ThrowIfNull(receivers);
                ValidateConfiguration(content.Configuration);

                var documents = receivers
                    .Select(receiver => CreateInvoiceDocument(content, receiver))
                    .ToArray();

                EnsureDocumentsExist(documents, nameof(receivers));
                return documents;
            },
            fullPath,
            cancellationToken);

    private static LetterDocument CreateLetterDocument(
        LetterContent content,
        ReceiverData receiver)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(receiver);
        return new LetterDocument(new LetterContext(content, receiver), content.Configuration);
    }

    private static LetterDocument CreateInvoiceDocument(
        InvoiceContent content,
        InvoiceReceiverData receiver)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(receiver);
        return new LetterDocument(new InvoiceContext(content, receiver), content.Configuration);
    }

    private static async Task<Result<FileInfo>> GenerateFile(
        Func<IDocument> documentFactory,
        string fullPath,
        CancellationToken cancellationToken)
    {
        try
        {
            var document = documentFactory();
            var bytes = await Generate(() => document.GeneratePdf(), cancellationToken);
            return await BytesToFile(bytes, fullPath, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (ArgumentException ex)
        {
            return new ExceptionFailure(ex);
        }
        catch (Exception ex)
        {
            return GenerationFailure(ex);
        }
    }

    private static async Task<Result<FileInfo>> GenerateFile(
        Func<IDocument[]> documentsFactory,
        string fullPath,
        CancellationToken cancellationToken)
    {
        try
        {
            var documents = documentsFactory();
            var bytes = await Generate(
                () => Document.Merge(documents).GeneratePdf(),
                cancellationToken);
            return await BytesToFile(bytes, fullPath, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (ArgumentException ex)
        {
            return new ExceptionFailure(ex);
        }
        catch (Exception ex)
        {
            return GenerationFailure(ex);
        }
    }

    private static Task<byte[]> Generate(
        Func<byte[]> generator,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.Run(generator, cancellationToken);
    }

    internal static void ValidateConfiguration(DocumentConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (configuration.Size.Width <= 0 || configuration.Size.Height <= 0)
        {
            throw new ArgumentException(
                "Document width and height must be greater than zero.",
                nameof(configuration));
        }

        if (configuration.FontSize <= 0)
        {
            throw new ArgumentException(
                "Document font size must be greater than zero.",
                nameof(configuration));
        }

        var margin = configuration.Margin;
        if (margin.Top < 0 || margin.Right < 0 || margin.Bottom < 0 || margin.Left < 0)
        {
            throw new ArgumentException(
                "Document margins cannot be negative.",
                nameof(configuration));
        }

        if (margin.Left + margin.Right >= configuration.Size.Width
            || margin.Top + margin.Bottom >= configuration.Size.Height)
        {
            throw new ArgumentException(
                "Document margins must leave positive content dimensions.",
                nameof(configuration));
        }
    }

    internal static void ValidateLabelConfiguration(LabelDocumentConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        if (configuration.Rows <= 0 || configuration.Columns <= 0)
        {
            throw new ArgumentException(
                "Label rows and columns must be greater than zero.",
                nameof(configuration));
        }
    }

    internal static void ValidateListColumns<T>(ListDocumentData<T> data)
    {
        if (data.Columns.Count == 0)
        {
            throw new ArgumentException(
                "At least one list column is required.",
                nameof(data));
        }

        foreach (var column in data.Columns)
        {
            ArgumentNullException.ThrowIfNull(column);

            if (!float.IsFinite(column.WidthMillimetres)
                || column.WidthMillimetres <= 0)
            {
                throw new ArgumentException(
                    "List column widths must be greater than zero.",
                    nameof(data));
            }

            ArgumentNullException.ThrowIfNull(column.ValueSelector);
        }

        var availableWidth = data.Configuration.Size.Width
            - data.Configuration.Margin.Left
            - data.Configuration.Margin.Right;
        var totalWidth = data.Columns.Sum(column => column.WidthMillimetres);

        if (totalWidth > availableWidth)
        {
            throw new ArgumentException(
                $"List column widths ({totalWidth} mm) exceed the available width ({availableWidth} mm).",
                nameof(data));
        }
    }

    private static void EnsureDocumentsExist(
        IDocument[] documents,
        string parameterName)
    {
        if (documents.Length == 0)
        {
            throw new ArgumentException(
                "At least one document is required.",
                parameterName);
        }
    }

    private static SystemFailure GenerationFailure(Exception ex) =>
        new(
            "Document generation",
            $"Could not generate PDF: {ex.Message}");

    internal static async Task<Result<FileInfo>> BytesToFile(
        byte[] bytes,
        string fullPath,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(fullPath)
            || !Path.IsPathFullyQualified(fullPath))
        {
            return new ExceptionFailure(
                new ArgumentException(
                    "A fully qualified file path is required.",
                    nameof(fullPath)));
        }

        try
        {
            fullPath = Path.GetFullPath(fullPath);
            if (string.IsNullOrEmpty(Path.GetFileName(fullPath)))
            {
                return new ExceptionFailure(
                    new ArgumentException(
                        "A fully qualified file path including a file name is required.",
                        nameof(fullPath)));
            }
        }
        catch (Exception ex)
        {
            return new ExceptionFailure(ex);
        }

        try
        {
            await File.WriteAllBytesAsync(fullPath, bytes, cancellationToken);
            return new FileInfo(fullPath);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return new SystemFailure(
                "Document generation",
                $"Could not write PDF to '{fullPath}': {ex.Message}");
        }
    }
}
