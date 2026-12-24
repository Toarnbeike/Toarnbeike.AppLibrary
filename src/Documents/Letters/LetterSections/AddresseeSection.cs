namespace Toarnbeike.AppLibrary.Letters.LetterSections;

internal sealed class AddresseeSection(AddresseeData data) 
    : AlineaSection(string.Join(Environment.NewLine,
        data.FullName ?? data.Name,
        data.Address,
        $"{data.Zipcode}  {data.City.ToUpper()}"));
