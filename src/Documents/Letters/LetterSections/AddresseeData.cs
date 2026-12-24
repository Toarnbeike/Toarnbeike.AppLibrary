namespace Toarnbeike.AppLibrary.Letters.LetterSections;

public sealed record AddresseeData(
    string Name,
    string Address,
    string Zipcode,
    string City,
    string? FullName = null);
