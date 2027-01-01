namespace Toarnbeike.AppLibrary.Lists;

/// <summary>
/// Defines one fixed-width column in a list document.
/// </summary>
public sealed record ListColumn<T>(
    string Title,
    float WidthMillimetres,
    Func<T, string> ValueSelector);
