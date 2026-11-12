using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Toarnbeike.AppLibrary.Failures;
using Toarnbeike.AppLibrary.Snapshots.Implementation;
using Toarnbeike.Results;
using Toarnbeike.Results.Extensions;
using Toarnbeike.Results.Failures;

namespace Toarnbeike.AppLibrary.Persistence;

internal sealed class JsonZipSnapshotReader(
    SnapshotRegistry registry, JsonSerializerOptions jsonOptions): ISnapshotReader
{
    /// <inheritdoc />
    public async Task<Result<List<SnapshotReadResult>>> Read(string identifier)
    {
        try
        {
            using var archive = await ZipFile.OpenReadAsync(identifier);
            var readResults = new List<SnapshotReadResult>();
            var result = Result.Success();
            foreach (var entry in archive.Entries.Where(entry => !string.IsNullOrEmpty(entry.Name)))
            {
                result = await result
                    .BindAsync(() => ReadDocument(entry))
                    .Tap(readResults.Add);
            }

            return result.WithValue(() => readResults);
        }
        catch (Exception ex)
        {
            return new ExceptionFailure(ex);
        }
    }

    private async Task<Result<SnapshotReadResult>> ReadDocument(ZipArchiveEntry entry)
    {
        var resourceName = entry.Name.Split(".")[0];
        var definition = registry.GetDefinition(resourceName);
        if (definition is null)
        {
            return new InvalidSnapshotDataFailure(resourceName);
        }

        using var stream = entry.Open();
        using var json = await JsonDocument.ParseAsync(stream);

        var root = json.RootElement;
        if (!root.TryGetProperty("schemaVersion", out var schemaVersionElement))
        {
            return new InvalidSnapshotDataFailure(resourceName);
        }

        var schemaVersion = schemaVersionElement.GetInt32();
        var snapshotType = registry.GetSnapshotType(definition, schemaVersion);

        if (snapshotType is null)
        {
            return new InvalidSnapshotDataFailure(resourceName, schemaVersion);
        }

        return await DeserializeDocument(resourceName, snapshotType, schemaVersion, root)
            .Map(document => new SnapshotReadResult(definition, document));
    }

    private async Task<Result<ISnapshotDocument>> DeserializeDocument(string resourceName, Type snapshotType, int schemaVersion, JsonElement root)
    {
        var collectionType = snapshotType.MakeArrayType();
        var items = root.GetProperty("items");
        var collection = await JsonSerializer.DeserializeAsync(new MemoryStream(Encoding.UTF8.GetBytes(items.GetRawText())), collectionType, jsonOptions);

        if (collection is null)
        {
            return new InvalidSnapshotDataFailure(resourceName, schemaVersion);
        }

        var documentType = typeof(SnapshotDocument<>).MakeGenericType(snapshotType);
        var document = Activator.CreateInstance(documentType, resourceName, collection);

        if (document is null)
        {
            return new InvalidSnapshotDataFailure(resourceName, schemaVersion);
        }

        return Result.Success((ISnapshotDocument)document);
    }
}