using System.IO.Compression;
using System.Text.Json;
using Toarnbeike.AppLibrary.Services;
using Toarnbeike.AppLibrary.Snapshots.Implementation;
using Toarnbeike.Results;
using Toarnbeike.Results.Failures;

namespace Toarnbeike.AppLibrary.Persistence;

/// <inheritdoc cref="ISnapshotWriter"/>
internal sealed class JsonZipSnapshotWriter(
    JsonSerializerOptions jsonOptions,
    IDateTimeProvider dateTimeProvider) : ISnapshotWriter
{
    /// <inheritdoc />
    public async Task<Result> Write(ISnapshotDocument[] documents, string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);

            var fileName = CreateFileName();
            var path = Path.Combine(directory, fileName);

            using var archive = await ZipFile.OpenAsync(path, ZipArchiveMode.Create);
            foreach (var document in documents)
            {
                await WriteDocument(archive, document);
            }

            return Result.Success();
        }
        catch (Exception ex)
        {
            return new ExceptionFailure(ex);
        }
    }

    private async Task WriteDocument(ZipArchive archive, ISnapshotDocument document)
    {
        var entry = archive.CreateEntry($"{document.ResourceName}.json", CompressionLevel.Optimal);
        using var stream = entry.Open();
        var jsonDocument = new SnapshotJsonDocument(document.SchemaVersion, document.Collection);
        await JsonSerializer.SerializeAsync(stream, jsonDocument, jsonOptions);
    }

    private string CreateFileName()
        => $"state-{dateTimeProvider.UtcNow:yyyyMMdd-HHmmss}.zip";
}
