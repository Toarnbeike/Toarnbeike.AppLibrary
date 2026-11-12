using Microsoft.Extensions.Options;
using Toarnbeike.AppLibrary.Configuration;
using Toarnbeike.AppLibrary.Failures;
using Toarnbeike.AppLibrary.Repositories;
using Toarnbeike.AppLibrary.Snapshots.Implementation;
using Toarnbeike.AppLibrary.State;
using Toarnbeike.Results;
using Toarnbeike.Results.Collections;
using Toarnbeike.Results.Extensions;

namespace Toarnbeike.AppLibrary.Persistence;

/// <inheritdoc cref="ISnapshotStore"/>
internal sealed class JsonZipSnapshotStore(
    SnapshotRegistry registry,
    ISnapshotReader snapshotReader,
    ISnapshotWriter snapshotWriter,
    IOptions<ApplicationConfiguration> appConfigOptions) : ISnapshotStore
{
    private readonly string _directory = appConfigOptions.Value.DataDirectory;

    /// <inheritdoc />
    public string GetLatestState() =>
        Directory
            .EnumerateFiles(_directory, "*.zip")
            .OrderByDescending(Path.GetFileName)
            .First();

    /// <inheritdoc />
    public string GetState(string identifier) =>
        Path.Combine(_directory, identifier);

    /// <inheritdoc />
    public IEnumerable<string> GetAvailableIdentifiers() =>
        Directory
            .EnumerateFiles(_directory, "*.zip")
            .Select(Path.GetFileName)
            .OfType<string>();

    /// <inheritdoc />
    public async Task<Result> Read(string state, IAggregateStore aggregateStore)
    {
        return await snapshotReader.Read(state)
            .BindTap(readResults => readResults
                .Select(readResult => LoadSnapshot(readResult.Definition, readResult.Document, aggregateStore))
                .Aggregate());
    }

    /// <inheritdoc />
    public async Task<Result> WriteAll(IAggregateStore aggregateStore)
    {
        var snapshots = await Task.WhenAll(registry.GetAllDefinitions()
            .Select(async definition => await definition.CreateSnapshot(aggregateStore)));

        return await snapshotWriter.Write(snapshots, _directory);
    }

    private Result LoadSnapshot(ISnapshotDefinition definition, ISnapshotDocument document, IAggregateStore aggregateStore)
    {
        while (document.SnapshotType != definition.CurrentSnapshotType)
        {
            var migration = registry.GetMigratorForSourceType(document.SnapshotType);

            if (migration is null)
            {
                return new InvalidSnapshotDataFailure(document.ResourceName, document.SchemaVersion);
            }

            document = migration.Migrate(document);
        }

        definition.LoadSnapshots(aggregateStore, document);
        return Result.Success();
    }
}