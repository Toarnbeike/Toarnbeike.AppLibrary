using Toarnbeike.AppLibrary.Entities;

namespace Toarnbeike.AppLibrary.Repositories;

/// <summary>
/// The IAggregateStore is the weakly typed backend of the repository.
/// It is responsible for generally storing and retrieving aggregates.
/// </summary>
public interface IAggregateStore
{
    /// <summary>
    /// Try to get an aggregate from the store by its id.
    /// </summary>
    /// <typeparam name="TAggregate">The type of the aggregate to retrieve</typeparam>
    /// <param name="id">The id of the aggregate to retrieve</param>
    /// <returns>The aggregate if found, otherwise None</returns>
    Task<Option<TAggregate>> Get<TAggregate>(IEntityId id)
        where TAggregate : IAggregate;

    /// <summary>
    /// Sets an aggregate in the store by its id.
    /// If the aggregate is None, it will remove the value from the store.
    /// </summary>
    /// <typeparam name="TAggregate">The type of the aggregate to set</typeparam>
    /// <param name="id">The id of the aggregate to set</param>
    /// <param name="aggregate">The aggregate to set</param>
    Task Set<TAggregate>(IEntityId id, Option<TAggregate> aggregate)
        where TAggregate : IAggregate;

    /// <summary>
    /// Gets all aggregates of a specific type from the store.
    /// </summary>
    /// <typeparam name="TAggregate">The type of the aggregates to retrieve</typeparam>
    /// <returns>An enumerable containing all aggregates of the specified type</returns>
    Task<IEnumerable<TAggregate>> GetAll<TAggregate>()
        where TAggregate : IAggregate;

    /// <summary>
    /// Replaces the complete aggregate store with the supplied aggregate snapshot.
    /// </summary>
    /// <remarks>
    /// The existing store is cleared before the supplied aggregates are grouped by
    /// runtime type. Call this operation once with all aggregate types from the
    /// complete snapshot, rather than once per type.
    /// </remarks>
    /// <param name="aggregates">All aggregates in the snapshot.</param>
    Task SetAll(IEnumerable<IAggregate> aggregates);
}