namespace Toarnbeike.AppLibrary.Configuration;

public interface IApplicationConfiguration
{
    /// <summary>
    /// Gets the directory where application data is stored.
    /// </summary>
    string DataDirectory { get; }
    
    /// <summary>
    /// Gets the directory where application logs are stored.
    /// </summary>
    string LogDirectory { get; }

    /// <summary>
    /// Gets the directory where exported files are stored.
    /// </summary>
    string ExportDirectory { get; }
}

[Obsolete("Use IApplicationConfiguration instead.")]
internal sealed class ApplicationConfiguration : IApplicationConfiguration
{
    public required string Directory { get; set; }

    public string DataDirectory => Path.Combine(Directory, "Data");
    public string LogDirectory => Path.Combine(Directory, "Logs");
    public string ExportDirectory => Path.Combine(Directory, "Export");
}