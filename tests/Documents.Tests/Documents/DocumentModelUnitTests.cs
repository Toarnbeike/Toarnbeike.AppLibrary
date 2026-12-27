using Toarnbeike.AppLibrary.Invoices;
using Toarnbeike.AppLibrary.Labels;
using Toarnbeike.AppLibrary.Letters;
using Toarnbeike.AppLibrary.Letters.LetterSections;

namespace Toarnbeike.AppLibrary.Documents;

public class DocumentModelUnitTests
{
    [Test]
    public void LabelDocumentConfiguration_DefaultValues_CalculateDimensions()
    {
        var configuration = LabelDocumentConfiguration.Default;

        configuration.LabelHeight.ShouldBe(
            (configuration.Size.Height - configuration.Margin.Top - configuration.Margin.Bottom)
            / configuration.Rows);
        configuration.LabelWidth.ShouldBe(
            (configuration.Size.Width - configuration.Margin.Left - configuration.Margin.Right)
            / configuration.Columns);
    }

    [Test]
    public void LabelDocumentConfiguration_ZeroRows_ThrowsWhenHeightIsRead()
    {
        var configuration = LabelDocumentConfiguration.Default with { Rows = 0 };

        Should.Throw<DivideByZeroException>(() => configuration.LabelHeight);
    }

    [Test]
    public void LabelDocumentConfiguration_ZeroColumns_ThrowsWhenWidthIsRead()
    {
        var configuration = LabelDocumentConfiguration.Default with { Columns = 0 };

        Should.Throw<DivideByZeroException>(() => configuration.LabelWidth);
    }

    [Test]
    public void ValidateConfiguration_ValidConfiguration_Succeeds()
    {
        Should.NotThrow(
            () => QuestPdfDocumentGenerator.ValidateConfiguration(
                DocumentConfiguration.Default));
    }

    [Test]
    public void ValidateConfiguration_ZeroWidth_ThrowsArgumentException()
    {
        var configuration = DocumentConfiguration.Default with
        {
            Size = new DocumentSize(0, 297)
        };

        Should.Throw<ArgumentException>(
            () => QuestPdfDocumentGenerator.ValidateConfiguration(configuration));
    }

    [Test]
    public void ValidateConfiguration_NegativeHeight_ThrowsArgumentException()
    {
        var configuration = DocumentConfiguration.Default with
        {
            Size = new DocumentSize(210, -1)
        };

        Should.Throw<ArgumentException>(
            () => QuestPdfDocumentGenerator.ValidateConfiguration(configuration));
    }

    [Test]
    public void ValidateConfiguration_ZeroFontSize_ThrowsArgumentException()
    {
        var configuration = DocumentConfiguration.Default with { FontSize = 0 };

        Should.Throw<ArgumentException>(
            () => QuestPdfDocumentGenerator.ValidateConfiguration(configuration));
    }

    [Test]
    public void ValidateConfiguration_NegativeMargin_ThrowsArgumentException()
    {
        var configuration = DocumentConfiguration.Default with
        {
            Margin = new DocumentMargin(40, -1, 40, 40)
        };

        Should.Throw<ArgumentException>(
            () => QuestPdfDocumentGenerator.ValidateConfiguration(configuration));
    }

    [Test]
    public void ValidateConfiguration_MarginsConsumeWidth_ThrowsArgumentException()
    {
        var configuration = DocumentConfiguration.Default with
        {
            Margin = new DocumentMargin(0, 105, 0, 105)
        };

        Should.Throw<ArgumentException>(
            () => QuestPdfDocumentGenerator.ValidateConfiguration(configuration));
    }

    [Test]
    public void ValidateConfiguration_MarginsConsumeHeight_ThrowsArgumentException()
    {
        var configuration = DocumentConfiguration.Default with
        {
            Margin = new DocumentMargin(149, 0, 148, 0)
        };

        Should.Throw<ArgumentException>(
            () => QuestPdfDocumentGenerator.ValidateConfiguration(configuration));
    }

    [Test]
    public void ValidateLabelConfiguration_ZeroRows_ThrowsArgumentException()
    {
        Should.Throw<ArgumentException>(
            () => QuestPdfDocumentGenerator.ValidateLabelConfiguration(
                LabelDocumentConfiguration.Default with { Rows = 0 }));
    }

    [Test]
    public void ValidateLabelConfiguration_ZeroColumns_ThrowsArgumentException()
    {
        Should.Throw<ArgumentException>(
            () => QuestPdfDocumentGenerator.ValidateLabelConfiguration(
                LabelDocumentConfiguration.Default with { Columns = 0 }));
    }

    [Test]
    public void LetterContext_Sections_ContainCommonAndLetterSpecificSections()
    {
        var context = new LetterContext(CreateLetterContent(), CreateReceiver());

        context.Sections.Count.ShouldBe(7);
        context.Sections[0].ShouldBeOfType<TitleSection>();
        context.Sections[1].ShouldBeOfType<AddresseeSection>();
        context.Sections[2].ShouldBeOfType<RightAlignedAlineaSection>();
        context.Sections[3].ShouldBeOfType<AlineaSection>();
        context.Sections[4].ShouldBeOfType<AlineaSection>();
        context.Sections[5].ShouldBeOfType<AlineaSection>();
        context.Sections[6].ShouldBeOfType<SenderSection>();
    }

    [Test]
    public void InvoiceContext_Sections_ContainCommonAndInvoiceSpecificSections()
    {
        var context = new InvoiceContext(CreateInvoiceContent(), CreateInvoiceReceiver());

        context.Sections.Count.ShouldBe(9);
        context.Sections[0].ShouldBeOfType<TitleSection>();
        context.Sections[4].ShouldBeOfType<AlineaSection>();
        context.Sections[5].ShouldBeOfType<InvoiceSection>();
        context.Sections[6].ShouldBeOfType<AlineaSection>();
        context.Sections[7].ShouldBeOfType<AlineaSection>();
        context.Sections[8].ShouldBeOfType<SenderSection>();
    }

    [Test]
    public void CreateCommonSections_InvalidInformation_ThrowsNullReferenceException()
    {
        Should.Throw<NullReferenceException>(
            () => LetterContext.CreateCommonSections(null!, CreateReceiver()));
    }

    [Test]
    public void CreateCommonSections_InvalidReceiver_ThrowsNullReferenceException()
    {
        Should.Throw<NullReferenceException>(
            () => LetterContext.CreateCommonSections(
                CreateCorrespondenceData(),
                null!));
    }

    [Test]
    public void LetterDocument_GetMetadata_UsesLibraryAuthor()
    {
        var document = new LetterDocument(
            new LetterContext(CreateLetterContent(), CreateReceiver()));

        document.GetMetadata().Author.ShouldBe("Toarnbeike");
    }

    private static LetterContent CreateLetterContent() =>
        new(CreateCorrespondenceData(), ["Paragraph"]);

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
}
