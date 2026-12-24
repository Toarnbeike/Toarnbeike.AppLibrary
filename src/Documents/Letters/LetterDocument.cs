using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Toarnbeike.AppLibrary.Documents;
using Toarnbeike.AppLibrary.Letters.LetterSections;

namespace Toarnbeike.AppLibrary.Letters;

public interface ILetterContext
{
    ILetterSection[] Sections { get; }
}

public abstract record LetterContextBase(
    string Title,
    AddresseeData Addressee,
    string SendPlace,
    DateOnly SendDate,
    string Salutation,
    string[] Content,
    string Greeting,
    SenderData Sender) : ILetterContext
{
    public ILetterSection[] Sections => [
        new TitleSection(Title),
        new AddresseeSection(Addressee),
        new RightAlignedAlineaSection($"{SendPlace}, {SendDate:dd.MM.yyyy}"),
        new AlineaSection(Salutation),
        new AlineaSection(Content),
        new AlineaSection(Greeting),
        new SenderSection(Sender)
        ];
}

public abstract record InvoiceContextBase(
    string Title,
    AddresseeData Addressee,
    string SendPlace,
    DateOnly SendDate,
    string Salutation,
    string[] ContentBeforeInvoiceTable,
    InvoiceLine[] InvoiceLines,
    string[] ContentAfterInvoiceTable,
    string Greeting,
    SenderData Sender) : ILetterContext
{
    public ILetterSection[] Sections => [
        new TitleSection(Title),
        new AddresseeSection(Addressee),
        new RightAlignedAlineaSection($"{SendPlace}, {SendDate:dd.MM.yyyy}"),
        new AlineaSection(Salutation),
        new AlineaSection(ContentBeforeInvoiceTable),
        new InvoiceSection(InvoiceLines),
        new AlineaSection(ContentAfterInvoiceTable),
        new AlineaSection(Greeting),
        new SenderSection(Sender)
        ];
}

internal class LetterDocument(ILetterContext context, DocumentConfiguration? configuration = null) 
    : DocumentBase(configuration ?? DocumentConfiguration.Default)
{
    protected override void ComposeContent(IContainer container)
    {
        container.Column(column =>
        {
            foreach (var briefSection in context.Sections)
            {
                column.Item().Component(briefSection);
            }
        });
    }
}