namespace Toarnbeike.AppLibrary.Labels;

/// <summary>
/// Represents the data for a single label, including the name and address.
/// </summary>
/// <param name="Name">The name to display on the label.</param>
/// <param name="Address">The address to display on the label.</param>
public readonly record struct LabelData(string Name, string Address)
{
    /// <summary>
    /// Print layout for the label. Places Name and Address on a separate line.
    /// </summary>
    public string PrintLayout => $"{Name}{Environment.NewLine}{Address}";
}
