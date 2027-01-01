using Toarnbeike.AppLibrary.Entities;
using Toarnbeike.AppLibrary.Transitions;

namespace Toarnbeike.AppLibrary.UoW;

/// <summary>
/// A UnitOfWork is the central transaction boundary.
/// All mutations and events are stored here, until the transaction is committed.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Apply a domain transition to the unit of work.
    /// </summary>
    /// <typeparam name="TAggregate">The type of the added aggregate</typeparam>
    /// <param name="transition">The domain transition to apply</param>
    /// <returns>
    /// The value stored by the unit of work, including audit or soft-delete metadata added during the operation.
    /// For a hard deletion, returns the transition value that was removed from the store.
    /// </returns>
    Task<TAggregate> ApplyTransition<TAggregate>(Transition<TAggregate> transition) 
        where TAggregate : IAggregate;

    /// <summary>
    /// Commits the current transaction, apply all domain events and storing the mutation batch.
    /// This does not persist the changes to file, persistence is done only when closing the application, or when the data store is explicitly flushed.
    /// </summary>
    /// <remarks>
    /// The caller must await this method before ending the current dependency-injection
    /// scope. Domain event handlers are resolved from and executed within that scope.
    /// </remarks>
    Task<Result> Commit(string mutationDescription);

    /// <summary>
    /// Rollback all changes made during the current transaction, discarding all changes and events.
    /// </summary>
    Task Rollback();
}