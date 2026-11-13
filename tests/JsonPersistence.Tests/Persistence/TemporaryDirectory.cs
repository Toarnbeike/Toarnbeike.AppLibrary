using System.IO.Compression;

namespace Toarnbeike.AppLibrary.Persistence;

internal sealed class TemporaryDirectory : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(
        System.IO.Path.GetTempPath(), $"JsonZipSnapshotTests-{Guid.NewGuid():N}");

    public TemporaryDirectory() => Directory.CreateDirectory(Path);

    public string CreateArchive(params (string Name, string? Content)[] entries)
    {
        var archivePath = System.IO.Path.Combine(Path, $"{Guid.NewGuid():N}.zip");
        using var archive = ZipFile.Open(archivePath, ZipArchiveMode.Create);
        foreach (var (name, content) in entries)
        {
            var entry = archive.CreateEntry(name);
            if (content is not null)
            {
                using var writer = new StreamWriter(entry.Open());
                writer.Write(content);
            }
        }

        return archivePath;
    }

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
