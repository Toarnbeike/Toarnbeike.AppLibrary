using Toarnbeike.AppLibrary.Documents;

namespace Toarnbeike.AppLibrary.Letters;

/// <summary>
/// Contains reusable content for letters.
/// </summary>
public sealed record LetterContent(
    CorrespondenceData Information,
    IReadOnlyList<string> Content)
{
    public DocumentConfiguration Configuration { get; init; } = DocumentConfiguration.Default;
}
