namespace Toarnbeike.AppLibrary.Labels;

/// <summary>
/// Describes the labels to generate in a PDF.
/// </summary>
public sealed record LabelDocumentData(
    IReadOnlyList<LabelData> Labels)
{
    public LabelDocumentConfiguration Configuration { get; init; } =
        LabelDocumentConfiguration.Default;
}
