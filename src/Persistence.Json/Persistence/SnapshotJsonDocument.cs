namespace Toarnbeike.AppLibrary.Persistence;

/// <summary>
/// Represents a JSON snapshot payload with a schema version and serialized items.
/// </summary>
/// <remarks>Use <c>SchemaVersion</c> to support compatibility across snapshot format changes.</remarks>
/// <param name="SchemaVersion">Gets the snapshot schema version used to interpret the payload format.</param>
/// <param name="Items">Gets the snapshot content represented as a JSON-serializable object.</param>
internal sealed record SnapshotJsonDocument(int SchemaVersion, object Items);