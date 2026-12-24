namespace Toarnbeike.AppLibrary.Failures;

/// <summary>Describes a rejected ordered collection operation.</summary>
/// <param name="Reason">The reason the operation was rejected.</param>
public sealed record OrderedCollectionFailure(string Reason) : DomainFailure(Reason);
