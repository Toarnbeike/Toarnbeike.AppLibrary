namespace Toarnbeike.AppLibrary.Documents;

/// <summary>
/// Defines the size of a document in mm.
/// </summary>
/// <param name="Width">The width of the document.</param>
/// <param name="Height">The height of the document.</param>
public readonly record struct DocumentSize(int Width, int Height)
{
    /// <summary>
    /// Document size for A4 paper in portrait orientation.
    /// </summary>
    public static DocumentSize A4_Portrait => new(210, 297);

    /// <summary>
    /// Document size for A4 paper in landscape orientation.
    /// </summary>
    public static DocumentSize A4_Landscape => new(297, 210);
}