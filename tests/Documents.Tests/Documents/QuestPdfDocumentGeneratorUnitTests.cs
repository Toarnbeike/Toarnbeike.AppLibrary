using Toarnbeike.AppLibrary.Documents;
using Toarnbeike.AppLibrary.DependencyInjection;
using Toarnbeike.AppLibrary.Invoices;
using Toarnbeike.AppLibrary.Labels;
using Toarnbeike.AppLibrary.Lists;
using Toarnbeike.AppLibrary.Letters;
using Toarnbeike.AppLibrary.Letters.LetterSections;
using Toarnbeike.AppLibrary.Services;
using Toarnbeike.Results;
using Microsoft.Extensions.DependencyInjection;

namespace Toarnbeike.AppLibrary.Documents;

public class QuestPdfDocumentGeneratorUnitTests
{
    private readonly QuestPdfDocumentGenerator generator =
        new(QuestPdfLicense.Community, new FixedDateTimeProvider());

    [Test]
    public void Constructor_UnknownLicense_ThrowsArgumentOutOfRangeException()
    {
        Should.Throw<ArgumentOutOfRangeException>(
            () => new QuestPdfDocumentGenerator(
                (QuestPdfLicense)999,
                new FixedDateTimeProvider()));
    }

    [Test]
    public void Constructor_NullDateTimeProvider_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(
            () => new QuestPdfDocumentGenerator(QuestPdfLicense.Community, null!));
    }

    [Test]
    public async Task BytesToFile_NullPath_ReturnsExceptionFailure()
    {
        var result = await QuestPdfDocumentGenerator.BytesToFile(
            "%PDF-"u8.ToArray(),
            null!,
            CancellationToken.None);

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task BytesToFile_WhitespacePath_ReturnsExceptionFailure()
    {
        var result = await QuestPdfDocumentGenerator.BytesToFile(
            "%PDF-"u8.ToArray(),
            "   ",
            CancellationToken.None);

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task BytesToFile_RelativePath_ReturnsExceptionFailure()
    {
        var result = await QuestPdfDocumentGenerator.BytesToFile(
            "%PDF-"u8.ToArray(),
            "document.pdf",
            CancellationToken.None);

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task BytesToFile_PathWithoutFileName_ReturnsExceptionFailure()
    {
        var result = await QuestPdfDocumentGenerator.BytesToFile(
            "%PDF-"u8.ToArray(),
            Path.EndsInDirectorySeparator(Path.GetTempPath())
                ? Path.GetTempPath()
                : Path.GetTempPath() + Path.DirectorySeparatorChar,
            CancellationToken.None);

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task BytesToFile_InvalidPath_ReturnsExceptionFailure()
    {
        var result = await QuestPdfDocumentGenerator.BytesToFile(
            "%PDF-"u8.ToArray(),
            $"C:\\invalid\0path.pdf",
            CancellationToken.None);

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task BytesToFile_NullBytes_ReturnsSystemFailure()
    {
        var result = await QuestPdfDocumentGenerator.BytesToFile(
            null!,
            CreateFullPath(),
            CancellationToken.None);

        GetFailure(result).ShouldBeOfType<SystemFailure>();
    }

    [Test]
    public async Task BytesToFile_MissingDirectory_ReturnsSystemFailure()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString(),
            "document.pdf");

        var result = await QuestPdfDocumentGenerator.BytesToFile(
            "%PDF-"u8.ToArray(),
            path,
            CancellationToken.None);

        GetFailure(result).ShouldBeOfType<SystemFailure>();
        File.Exists(path).ShouldBeFalse();
    }

    [Test]
    public async Task BytesToFile_DirectoryAsFile_ReturnsSystemFailure()
    {
        var path = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).FullName;

        var result = await QuestPdfDocumentGenerator.BytesToFile(
            "%PDF-"u8.ToArray(),
            path,
            CancellationToken.None);

        GetFailure(result).ShouldBeOfType<SystemFailure>();
    }

    [Test]
    public async Task BytesToFile_CancelledToken_ThrowsOperationCancelledException()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");

        await Should.ThrowAsync<OperationCanceledException>(
            () => QuestPdfDocumentGenerator.BytesToFile(
                "%PDF-"u8.ToArray(),
                path,
                cancellation.Token));
    }

    [Test]
    public async Task BytesToFile_ValidPath_ReturnsFileInfoWithWrittenBytes()
    {
        var bytes = "%PDF-test"u8.ToArray();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");

        var result = await QuestPdfDocumentGenerator.BytesToFile(
            bytes,
            path,
            CancellationToken.None);

        var file = result switch
        {
            FileInfo value => value,
            Failure failure => throw new InvalidOperationException(failure.Message)
        };
        file.FullName.ShouldBe(path);
        (await File.ReadAllBytesAsync(path)).ShouldBe(bytes);
    }

    [Test]
    public async Task BytesToFile_ExistingFile_OverwritesContent()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");
        await File.WriteAllTextAsync(path, "old");

        var result = await QuestPdfDocumentGenerator.BytesToFile(
            "%PDF-new"u8.ToArray(),
            path,
            CancellationToken.None);

        result.ShouldBeOfType<Result<FileInfo>>();
        (await File.ReadAllBytesAsync(path)).ShouldBe("%PDF-new"u8.ToArray());
    }

    [Test]
    public async Task PrintLabels_NullData_ReturnsExceptionFailure()
    {
        var result = await generator.PrintLabels(null!, CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintLetter_NullContent_ReturnsExceptionFailure()
    {
        var result = await generator.PrintLetter(null!, CreateReceiver(), CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintLetter_NullReceiver_ReturnsExceptionFailure()
    {
        var result = await generator.PrintLetter(
            CreateLetterContent(),
            null!,
            CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintLetters_NullContent_ReturnsExceptionFailure()
    {
        var result = await generator.PrintLetters(
            null!,
            [CreateReceiver()],
            CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintLetters_NullReceivers_ReturnsExceptionFailure()
    {
        var result = await generator.PrintLetters(
            CreateLetterContent(),
            null!,
            CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintLetters_EmptyReceivers_ReturnsExceptionFailure()
    {
        var result = await generator.PrintLetters(
            CreateLetterContent(),
            Array.Empty<ReceiverData>(),
            CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintInvoice_NullContent_ReturnsExceptionFailure()
    {
        var result = await generator.PrintInvoice(
            null!,
            CreateInvoiceReceiver(),
            CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintInvoice_NullReceiver_ReturnsExceptionFailure()
    {
        var result = await generator.PrintInvoice(
            CreateInvoiceContent(),
            null!,
            CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintInvoices_NullContent_ReturnsExceptionFailure()
    {
        var result = await generator.PrintInvoices(
            null!,
            [CreateInvoiceReceiver()],
            CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintInvoices_NullReceivers_ReturnsExceptionFailure()
    {
        var result = await generator.PrintInvoices(
            CreateInvoiceContent(),
            null!,
            CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintInvoices_EmptyReceivers_ReturnsExceptionFailure()
    {
        var result = await generator.PrintInvoices(
            CreateInvoiceContent(),
            Array.Empty<InvoiceReceiverData>(),
            CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintLetter_CancelledToken_ThrowsOperationCancelledException()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Should.ThrowAsync<OperationCanceledException>(
            () => generator.PrintLetter(
                CreateLetterContent(),
                CreateReceiver(),
                CreateFullPath(),
                cancellation.Token));
    }

    [Test]
    public async Task PrintLetter_InvalidDocumentConfiguration_ReturnsExceptionFailure()
    {
        var content = CreateLetterContent() with
        {
            Configuration = new DocumentConfiguration(
                DocumentMargin.Uniform(40),
                new DocumentSize(0, 297))
        };

        var result = await generator.PrintLetter(
            content,
            CreateReceiver(),
            CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintLabels_InvalidLabelConfiguration_ReturnsExceptionFailure()
    {
        var data = new LabelDocumentData([new LabelData("Name", "Address")])
        {
            Configuration = LabelDocumentConfiguration.Default with { Rows = 0 }
        };

        var result = await generator.PrintLabels(data, CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintList_NullData_ReturnsExceptionFailure()
    {
        var result = await generator.PrintList<ListItem>(null!, CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintList_NullItems_ReturnsExceptionFailure()
    {
        var data = new ListDocumentData<ListItem>(
            "Title",
            null!,
            [new ListColumn<ListItem>("Name", 40, item => item.Name)]);

        var result = await generator.PrintList(data, CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintList_NullColumns_ReturnsExceptionFailure()
    {
        var data = new ListDocumentData<ListItem>(
            "Title",
            [],
            null!);

        var result = await generator.PrintList(data, CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintList_NoColumns_ReturnsExceptionFailure()
    {
        var data = new ListDocumentData<ListItem>("Title", [], []);

        var result = await generator.PrintList(data, CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintList_NonPositiveColumnWidth_ReturnsExceptionFailure()
    {
        var data = new ListDocumentData<ListItem>(
            "Title",
            [new ListItem("Name")],
            [new ListColumn<ListItem>("Name", 0, item => item.Name)]);

        var result = await generator.PrintList(data, CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintList_NonFiniteColumnWidth_ReturnsExceptionFailure()
    {
        var data = new ListDocumentData<ListItem>(
            "Title",
            [new ListItem("Name")],
            [new ListColumn<ListItem>("Name", float.NaN, item => item.Name)]);

        var result = await generator.PrintList(data, CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintList_NullValueSelector_ReturnsExceptionFailure()
    {
        var data = new ListDocumentData<ListItem>(
            "Title",
            [new ListItem("Name")],
            [new ListColumn<ListItem>("Name", 40, null!)]);

        var result = await generator.PrintList(data, CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintList_ColumnsWiderThanPage_ReturnsExceptionFailure()
    {
        var data = new ListDocumentData<ListItem>(
            "Title",
            [new ListItem("Name")],
            [
                new ListColumn<ListItem>("First", 80, item => item.Name),
                new ListColumn<ListItem>("Second", 80, item => item.Name)
            ]);

        var result = await generator.PrintList(data, CreateFullPath());

        GetFailure(result).ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintList_SelectorThrows_ReturnsSystemFailure()
    {
        var data = new ListDocumentData<ListItem>(
            "Title",
            [new ListItem("Name")],
            [
                new ListColumn<ListItem>(
                    "Name",
                    40,
                    _ => throw new InvalidOperationException("Selector failed."))
            ]);

        var result = await generator.PrintList(data, CreateFullPath());

        GetFailure(result).ShouldBeOfType<SystemFailure>();
    }

    [Test]
    public void AddQuestPdfPrinting_NullServices_ThrowsArgumentNullException()
    {
        Should.Throw<ArgumentNullException>(
            () => AddQuestPdfPrintingExtensions.AddQuestPdfPrinting(
                null!,
                QuestPdfLicense.Community));
    }

    [Test]
    public void AddQuestPdfPrinting_InvalidLicense_ThrowsArgumentOutOfRangeException()
    {
        var services = new ServiceCollection();

        Should.Throw<ArgumentOutOfRangeException>(
            () => services.AddQuestPdfPrinting((QuestPdfLicense)999));
    }

    private static string CreateFullPath() =>
        Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.pdf");

    private static LetterContent CreateLetterContent() =>
        new(
            CreateCorrespondenceData(),
            ["Paragraph"]);

    private static InvoiceContent CreateInvoiceContent() =>
        new(
            CreateCorrespondenceData(),
            ["Before"],
            ["After"],
            "Total");

    private static CorrespondenceData CreateCorrespondenceData() =>
        new(
            "Title",
            "Place",
            new DateOnly(2026, 12, 27),
            "Kind regards,",
            new SenderData(
                "Sender",
                "Function",
                "Street 1",
                "1000 AA",
                "City",
                "123",
                "sender@example.com"));

    private static ReceiverData CreateReceiver() =>
        new(CreateAddressee(), "Dear receiver,");

    private static InvoiceReceiverData CreateInvoiceReceiver() =>
        new(
            CreateAddressee(),
            "Dear receiver,",
            [new InvoiceLine("Service", 100m)]);

    private static AddresseeData CreateAddressee() =>
        new("Receiver", "Street 2", "2000 BB", "City");

    private sealed record ListItem(string Name);

    private sealed class FixedDateTimeProvider : IDateTimeProvider
    {
        public DateTime UtcNow => new(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);
        public DateTimeOffset Now => new(UtcNow);
        public DateOnly Today => new(2026, 12, 27);
    }

    private static Failure GetFailure(Result<FileInfo> result) =>
        result switch
        {
            Failure failure => failure,
            _ => throw new InvalidOperationException("Expected failure.")
        };
}
