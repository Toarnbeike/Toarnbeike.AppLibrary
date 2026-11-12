using Toarnbeike.Results;

namespace Toarnbeike.AppLibrary.Failures;

internal sealed record InvalidSnapshotDataFailure(string ResourceName, int? SchemaVersion = null)
    : Failure($"Invalid snapshot data for resource '{ResourceName}'{(SchemaVersion.HasValue ? $" with schema version '{SchemaVersion.Value}'" : string.Empty)}.", FailureCategory.External);
