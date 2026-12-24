namespace Toarnbeike.AppLibrary.Documents;

/// <summary>
/// Defines the margin and size settings for a document.
/// This record is open for inheritance, allowing for the creation of specialized configurations for different document types.
/// </summary>
/// <param name="Margin">The margin settings for the document.</param>
/// <param name="Size">The page size settings for the document.</param>
public record DocumentConfiguration(DocumentMargin Margin, DocumentSize Size, int FontSize = 11)
{
    public static DocumentConfiguration Default => new(DocumentMargin.LetterDefault, DocumentSize.A4_Portrait);
}
