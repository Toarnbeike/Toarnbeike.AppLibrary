using Toarnbeike.Results;

namespace Toarnbeike.AppLibrary.Persistence;

/// <summary>
/// Reader for reading snapshot documents from persisted from a target directory.
/// </summary>
internal interface ISnapshotReader
{
    /// <summary>
    /// Reads snapshot data from the specified directory.
    /// </summary>
    /// <param name="directory">The path to the directory containing snapshot data.</param>
    /// <returns>A task that represents the asynchronous read operation. The task result contains either a list of snapshot read
    /// results or an error.</returns>
    Task<Result<List<SnapshotReadResult>>> Read(string directory);
}
