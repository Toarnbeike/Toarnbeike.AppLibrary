using Toarnbeike.AppLibrary.Letters.LetterSections;

namespace Toarnbeike.AppLibrary.Letters;

/// <summary>
/// Contains correspondence information that is shared by all receivers.
/// </summary>
public sealed record CorrespondenceData(
    string Title,
    string SendPlace,
    DateOnly SendDate,
    string Salutation,
    SenderData Sender);
