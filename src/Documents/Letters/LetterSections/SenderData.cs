namespace Toarnbeike.AppLibrary.Letters.LetterSections;

public sealed record SenderData(
    string Name,
    string Function,
    string Address,
    string Zipcode,
    string City,
    string Phone,
    string Email);
