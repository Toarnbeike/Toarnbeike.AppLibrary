namespace Toarnbeike.AppLibrary.Documents;

/// <summary>
/// Defines a margin of a document
/// </summary>
/// <param name="Top">Top margin in mm</param>
/// <param name="Left">Left margin in mm</param>
/// <param name="Bottom">Bottom margin in mm</param>
/// <param name="Right">Right margin in mm</param>
public readonly record struct DocumentMargin(int Top, int Left, int Bottom, int Right)
{
    /// <summary>
    /// Create a new document margin with a uniform margin all around
    /// </summary>
    /// <param name="margin">The margin in mm</param>
    public static DocumentMargin Uniform(int margin) => new(margin, margin, margin, margin);

    /// <summary>
    /// Create a new document margin with a margin that is the same top and bottom as well as left and right.
    /// </summary>
    /// <param name="horizontal">The horizontal (left and right) margin in mm</param>
    /// <param name="vertical">The vertical (top and bottom) margin in mm</param>
    public static DocumentMargin Symmetric(int horizontal, int vertical) => new(vertical, horizontal, vertical, horizontal);

    /// <summary>
    /// Get an instance of the document margin used in an labeldocument.
    /// </summary>
    public static DocumentMargin LabelDefault => Symmetric(0, 3);

    /// <summary>
    /// Get an instance of the document margin used in a letter.
    /// </summary>
    public static DocumentMargin LetterDefault => Uniform(40);
}