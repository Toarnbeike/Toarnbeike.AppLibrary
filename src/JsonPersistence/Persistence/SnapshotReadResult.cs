using Toarnbeike.AppLibrary.Snapshots.Implementation;

namespace Toarnbeike.AppLibrary.Persistence;

/// <summary>
/// A snapshot read result contains the snapshot definition and document.
/// </summary>
/// <param name="Definition">The snapshot definition associated with the result.</param>
/// <param name="Document">The snapshot document returned by the read operation.</param>
internal sealed record SnapshotReadResult(ISnapshotDefinition Definition, ISnapshotDocument Document);