using Toarnbeike.AppLibrary.Documents;
using Toarnbeike.AppLibrary.Letters.LetterSections;

namespace Toarnbeike.AppLibrary.Letters;

/// <summary>
/// Provides convenience factories for letter data.
/// </summary>
public static class Letter
{
    /// <summary>
    /// Creates reusable letter content with the default document configuration.
    /// </summary>
    public static LetterContent Content(
        CorrespondenceData information,
        IReadOnlyList<string> paragraphs) =>
        new(information, paragraphs);

    /// <summary>
    /// Creates reusable letter content with a custom document configuration.
    /// </summary>
    public static LetterContent Content(
        CorrespondenceData information,
        IReadOnlyList<string> paragraphs,
        DocumentConfiguration configuration) =>
        new(information, paragraphs) { Configuration = configuration };

    /// <summary>
    /// Creates receiver-specific letter data.
    /// </summary>
    public static ReceiverData Receiver(
        AddresseeData addressee,
        string greeting) =>
        new(addressee, greeting);
}
