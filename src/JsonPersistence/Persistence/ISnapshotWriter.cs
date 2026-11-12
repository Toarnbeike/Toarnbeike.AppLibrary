using Toarnbeike.AppLibrary.Snapshots.Implementation;
using Toarnbeike.Results;

namespace Toarnbeike.AppLibrary.Persistence;

/// <summary>
/// Writer for persisting snapshot documents to a target directory.
/// </summary>
internal interface ISnapshotWriter
{
    /// <summary>
    /// Asynchronously writes the specified snapshot documents to the target directory.
    /// </summary>
    /// <param name="documents">The snapshot documents to write.</param>
    /// <param name="directory">The path of the directory where the documents are written.</param>
    /// <returns>A task that represents the asynchronous write operation and contains the operation result.</returns>
    Task<Result> Write(ISnapshotDocument[] documents, string directory);
}
