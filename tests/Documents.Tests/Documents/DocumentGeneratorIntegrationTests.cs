using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Toarnbeike.AppLibrary.DependencyInjection;
using Toarnbeike.AppLibrary.Documents;
using Toarnbeike.AppLibrary.Invoices;
using Toarnbeike.AppLibrary.Labels;
using Toarnbeike.AppLibrary.Letters;
using Toarnbeike.AppLibrary.Letters.LetterSections;
using Toarnbeike.Results;

namespace Toarnbeike.AppLibrary.Documents;

public class DocumentGeneratorIntegrationTests
{
    private readonly IDocumentGenerator generator =
        new QuestPdfDocumentGenerator(QuestPdfLicense.Community);

    [Test]
    public async Task PrintLabels_GeneratesPdf()
    {
        var file = CreateOutputFile();
        var result = await generator.PrintLabels(new LabelDocumentData(
        [
            new LabelData("Ada Lovelace", "St. James's Square 1"),
            new LabelData("Grace Hopper", "Arlington Boulevard 2")
        ]), file.FullName);

        AssertPdfFile(result, file, 1);
        AssertA4Portrait(file);
    }

    [Test]
    public async Task PrintLetter_GeneratesPdf()
    {
        var file = CreateOutputFile();
        var result = await generator.PrintLetter(
            CreateContent("Letter title"),
            CreateReceiver(),
            file.FullName);

        AssertPdfFile(result, file);
        AssertA4Portrait(file);
    }

    [Test]
    public async Task PrintInvoice_GeneratesPdf()
    {
        var file = CreateOutputFile();
        var result = await generator.PrintInvoice(
            CreateInvoiceContent("Invoice title"),
            CreateInvoiceReceiver(),
            file.FullName);

        AssertPdfFile(result, file);
        AssertA4Portrait(file);
    }

    [Test]
    public async Task PrintLetters_GeneratesOnePdfContainingAllLetterPages()
    {
        ReceiverData[] receivers =
        [
            CreateReceiver("First receiver"),
            CreateReceiver("Second receiver")
        ];
        var content = CreateContent("Batch letter");
        var singleFiles = new[] { CreateOutputFile(), CreateOutputFile() };
        var expectedPageCount = AssertPdfFile(
                await generator.PrintLetter(content, receivers[0], singleFiles[0].FullName),
                singleFiles[0])
            + AssertPdfFile(
                await generator.PrintLetter(content, receivers[1], singleFiles[1].FullName),
                singleFiles[1]);

        var file = CreateOutputFile();
        var result = await generator.PrintLetters(content, receivers, file.FullName);

        AssertPdfFile(result, file, expectedPageCount);
    }

    [Test]
    public async Task PrintInvoices_GeneratesOnePdfContainingAllInvoicePages()
    {
        InvoiceReceiverData[] receivers =
        [
            CreateInvoiceReceiver("First receiver", 125m),
            CreateInvoiceReceiver("Second receiver", 250m)
        ];
        var content = CreateInvoiceContent("Batch invoice");
        var singleFiles = new[] { CreateOutputFile(), CreateOutputFile() };
        var expectedPageCount = AssertPdfFile(
                await generator.PrintInvoice(content, receivers[0], singleFiles[0].FullName),
                singleFiles[0])
            + AssertPdfFile(
                await generator.PrintInvoice(content, receivers[1], singleFiles[1].FullName),
                singleFiles[1]);

        var file = CreateOutputFile();
        var result = await generator.PrintInvoices(content, receivers, file.FullName);

        AssertPdfFile(result, file, expectedPageCount);
    }

    [Test]
    public void PublicApi_DoesNotExposeQuestPdfTypes()
    {
        var exposedNamespaces = typeof(IDocumentGenerator)
            .Assembly
            .GetExportedTypes()
            .SelectMany(type => type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            .SelectMany(GetSignatureTypes)
            .SelectMany(ExpandType)
            .Where(type => type.Namespace?.StartsWith("QuestPDF", StringComparison.Ordinal) == true);

        exposedNamespaces.ShouldBeEmpty();
    }

    [Test]
    public async Task PrintLetter_InvalidPath_ReturnsExceptionFailure()
    {
        var result = await generator.PrintLetter(
            CreateContent("Letter title"),
            CreateReceiver(),
            "relative.pdf");

        var failure = result switch
        {
            Failure value => value,
            _ => throw new InvalidOperationException("Expected failure.")
        };
        failure.ShouldBeOfType<ExceptionFailure>();
    }

    [Test]
    public async Task PrintLetter_UnwritablePath_ReturnsSystemFailure()
    {
        var result = await generator.PrintLetter(
            CreateContent("Letter title"),
            CreateReceiver(),
            Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "letter.pdf"));

        var failure = result switch
        {
            Failure value => value,
            _ => throw new InvalidOperationException("Expected failure.")
        };
        failure.ShouldBeOfType<SystemFailure>();
    }

    [Test]
    public async Task PrintLetter_ExistingFile_OverwritesFile()
    {
        var file = CreateOutputFile();
        await File.WriteAllTextAsync(file.FullName, "old content");

        var result = await generator.PrintLetter(
            CreateContent("Letter title"),
            CreateReceiver(),
            file.FullName);

        AssertPdfFile(result, file);
        File.ReadAllBytes(file.FullName).ShouldNotBe(Encoding.UTF8.GetBytes("old content"));
    }

    [Test]
    public void AddQuestPdfPrinting_RegistersDocumentGenerator()
    {
        var services = new ServiceCollection();

        services.AddQuestPdfPrinting(QuestPdfLicense.Community);

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IDocumentGenerator>()
            .ShouldBeOfType<QuestPdfDocumentGenerator>();
    }

    private static LetterContent CreateContent(string title) =>
        new(
            CreateCorrespondenceData(title),
            ["First paragraph.", "Second paragraph."]);

    private static InvoiceContent CreateInvoiceContent(string title) =>
        new(
            CreateCorrespondenceData(title),
            ["Please find the invoice below."],
            ["Payment is requested within 30 days."],
            "Total");

    private static CorrespondenceData CreateCorrespondenceData(string title) =>
        new(
            title,
            "Amsterdam",
            new DateOnly(2026, 12, 24),
            "Kind regards,",
            new SenderData(
                "Sender",
                "Developer",
                "Side Street 2",
                "1000 AA",
                "Amsterdam",
                "+31 20 1234567",
                "sender@example.com"));

    private static ReceiverData CreateReceiver(string name = "Example B.V.") =>
        new(
            new AddresseeData(name, "Main Street 1", "1000 AA", "Amsterdam"),
            $"Dear {name},");

    private static InvoiceReceiverData CreateInvoiceReceiver(
        string name = "Example B.V.",
        decimal amount = 125m) =>
        new(
            new AddresseeData(name, "Main Street 1", "1000 AA", "Amsterdam"),
            $"Dear {name},",
            [new InvoiceLine("Consulting", amount)]);

    private static int AssertPdfFile(
        Result<FileInfo> result,
        FileInfo expectedFile,
        int? expectedPageCount = null)
    {
        var actualFile = result switch
        {
            FileInfo file => file,
            Failure failure => throw new InvalidOperationException(failure.Message)
        };
        actualFile.FullName.ShouldBe(expectedFile.FullName);
        actualFile.Exists.ShouldBeTrue();

        var pdf = File.ReadAllBytes(actualFile.FullName);
        pdf.Length.ShouldBeGreaterThan(0);
        Encoding.ASCII.GetString(pdf, 0, 5).ShouldBe("%PDF-");

        var pageCount = Regex.Matches(
            Encoding.ASCII.GetString(pdf),
            @"/Type\s*/Page(?!s)\b").Count;

        if (expectedPageCount is not null)
        {
            pageCount.ShouldBe(expectedPageCount.Value);
        }

        return pageCount;
    }

    private static FileInfo CreateOutputFile()
    {
        var directory = Directory.CreateDirectory(
            Path.Combine(Path.GetTempPath(), "AppLibrary.Documents.Tests", Guid.NewGuid().ToString()));
        return new FileInfo(Path.Combine(directory.FullName, $"{Guid.NewGuid()}.pdf"));
    }

    private static void AssertA4Portrait(FileInfo file)
    {
        var pdf = Encoding.ASCII.GetString(File.ReadAllBytes(file.FullName));
        var match = Regex.Match(
            pdf,
            @"/MediaBox\s*\[\s*0(?:\.0+)?\s+0(?:\.0+)?\s+([0-9.]+)\s+([0-9.]+)\s*\]");

        match.Success.ShouldBeTrue("The PDF page dictionary must contain a MediaBox.");

        var width = double.Parse(
            match.Groups[1].Value,
            System.Globalization.CultureInfo.InvariantCulture);
        var height = double.Parse(
            match.Groups[2].Value,
            System.Globalization.CultureInfo.InvariantCulture);

        width.ShouldBeInRange(595.0, 596.0);
        height.ShouldBeInRange(841.0, 843.0);
        (height > width).ShouldBeTrue();
    }

    private static IEnumerable<Type> GetSignatureTypes(MemberInfo member)
    {
        if (member is MethodInfo method)
        {
            yield return method.ReturnType;

            foreach (var parameter in method.GetParameters())
            {
                yield return parameter.ParameterType;
            }
        }
        else if (member is PropertyInfo property)
        {
            yield return property.PropertyType;
        }
        else if (member is FieldInfo field)
        {
            yield return field.FieldType;
        }
        else if (member is ConstructorInfo constructor)
        {
            foreach (var parameter in constructor.GetParameters())
            {
                yield return parameter.ParameterType;
            }
        }
    }

    private static IEnumerable<Type> ExpandType(Type type)
    {
        yield return type;

        if (type.IsArray)
        {
            foreach (var elementType in ExpandType(type.GetElementType()!))
            {
                yield return elementType;
            }
        }

        foreach (var argument in type.GetGenericArguments())
        {
            foreach (var argumentType in ExpandType(argument))
            {
                yield return argumentType;
            }
        }
    }
}
