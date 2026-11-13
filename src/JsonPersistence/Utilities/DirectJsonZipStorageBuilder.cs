using System.Text.Json;
using Toarnbeike.AppLibrary.Persistence;
using Toarnbeike.AppLibrary.Services;
using Toarnbeike.AppLibrary.Snapshots;
using Toarnbeike.AppLibrary.Snapshots.Implementation;

namespace Toarnbeike.AppLibrary.Utilities;

/// <summary>
/// Utility class for cases where the application creates snapshots directly without aggregates.
/// Useful typically for migration from one system to another.
/// </summary>
public sealed class DirectJsonZipStorageBuilder
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly JsonZipSnapshotWriter _writer;

    public DirectJsonZipStorageBuilder()
    {
        _writer = new JsonZipSnapshotWriter(_jsonOptions, new SystemDateTimeProvider());
    }

    private readonly List<ISnapshotDocument> _documents = [];

    public DirectJsonZipStorageBuilder AddSnapshots<TSnapshot>(string resourceName,
        IReadOnlyList<TSnapshot> snapshots) where TSnapshot : ISnapshot
    {
        var document = new SnapshotDocument<TSnapshot>(resourceName, snapshots.ToArray());
        _documents.Add(document);

        return this;
    }

    public async Task SaveZip(string directory)
    {
        await _writer.Write(_documents.ToArray(), directory);
    }
}
