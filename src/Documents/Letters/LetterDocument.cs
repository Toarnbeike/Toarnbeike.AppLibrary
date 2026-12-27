using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Toarnbeike.AppLibrary.Documents;
using Toarnbeike.AppLibrary.Invoices;
using Toarnbeike.AppLibrary.Letters.LetterSections;

namespace Toarnbeike.AppLibrary.Letters;

internal interface ILetterContext
{
    IReadOnlyList<ILetterSection> Sections { get; }
}

internal sealed class LetterContext(LetterContent content, ReceiverData receiver) : ILetterContext
{
    public IReadOnlyList<ILetterSection> Sections =>
    [
        .. CreateCommonSections(content.Information, receiver),
        new AlineaSection(content.Content.ToArray()),
        new AlineaSection(content.Information.Salutation),
        new SenderSection(content.Information.Sender)
    ];

    internal static ILetterSection[] CreateCommonSections(
        CorrespondenceData information,
        ReceiverData receiver) =>
    [
        new TitleSection(information.Title),
        new AddresseeSection(receiver.Addressee),
        new RightAlignedAlineaSection($"{information.SendPlace}, {information.SendDate:dd.MM.yyyy}"),
        new AlineaSection(receiver.Greeting)
    ];
}

internal sealed class InvoiceContext(
    InvoiceContent content,
    InvoiceReceiverData receiver) : ILetterContext
{
    public IReadOnlyList<ILetterSection> Sections =>
    [
        .. LetterContext.CreateCommonSections(content.Information, receiver),
        new AlineaSection(content.ContentBeforeInvoiceTable.ToArray()),
        new InvoiceSection(receiver.InvoiceLines.ToArray(), content.TotalDescription),
        new AlineaSection(content.ContentAfterInvoiceTable.ToArray()),
        new AlineaSection(content.Information.Salutation),
        new SenderSection(content.Information.Sender)
    ];
}

internal sealed class LetterDocument(
    ILetterContext context,
    DocumentConfiguration? configuration = null)
    : DocumentBase(configuration ?? DocumentConfiguration.Default)
{
    protected override void ComposeContent(IContainer container)
    {
        container.Column(column =>
        {
            foreach (var section in context.Sections)
            {
                column.Item().Component(section);
            }
        });
    }
}
