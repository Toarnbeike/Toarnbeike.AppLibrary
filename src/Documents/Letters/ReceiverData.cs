using Toarnbeike.AppLibrary.Letters.LetterSections;

namespace Toarnbeike.AppLibrary.Letters;

/// <summary>
/// Contains receiver-specific letter information.
/// </summary>
public record ReceiverData(
    AddresseeData Addressee,
    string Greeting);
