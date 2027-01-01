using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Toarnbeike.AppLibrary.Documents;

/// <summary>
/// Base for all documents created using this library.
/// Sets the author name and configures the page using the provided parameters.
/// </summary>
/// <param name="margin">The margin for the document.</param>
/// <param name="size">The size of the paper used.</param>
internal abstract class DocumentBase(DocumentConfiguration configuration) : IDocument
{
    public virtual DocumentMetadata GetMetadata() => new() { Author = "Toarnbeike" };

    public void Compose(IDocumentContainer container)
    {
        container
            .Page(page =>
            {
                page.Size(configuration.Size.Width, configuration.Size.Height, Unit.Millimetre);

                page.MarginTop(configuration.Margin.Top, Unit.Millimetre);
                page.MarginRight(configuration.Margin.Right, Unit.Millimetre);
                page.MarginBottom(configuration.Margin.Bottom, Unit.Millimetre);
                page.MarginLeft(configuration.Margin.Left, Unit.Millimetre);

                page.DefaultTextStyle(style => style.FontSize(configuration.FontSize));

                page.Content().Element(ComposeContent);
                page.Footer().Element(ComposeFooter);
            });
    }

    /// <summary>
    /// Configures the document content by specifying its layout structure and visual element.
    /// </summary>
    /// <param name="container">The document container used for defining content via the FluentAPI.</param>
    protected abstract void ComposeContent(IContainer container);

    /// <summary>
    /// Configures footer content for documents that need one.
    /// </summary>
    protected virtual void ComposeFooter(IContainer container)
    {
    }
}
