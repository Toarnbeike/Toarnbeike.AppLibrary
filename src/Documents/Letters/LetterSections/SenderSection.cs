namespace Toarnbeike.AppLibrary.Letters.LetterSections;

internal sealed class SenderSection(SenderData data)
    : AlineaSection(string.Join(Environment.NewLine,
        data.Name,
        data.Function,
        "",
        data.Address,
        $"{data.Zipcode}  {data.City.ToUpper()}",
        $"T: {data.Phone}",
        $"E: {data.Email}"));