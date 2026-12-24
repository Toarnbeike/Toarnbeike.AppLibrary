#pragma warning disable S2436
using System.Collections;
using Toarnbeike.AppLibrary.Failures;
using Toarnbeike.AppLibrary.Transitions;

namespace Toarnbeike.AppLibrary.Entities;

/// <summary>
/// A read-only view over an aggregate's ordered entities that creates aggregate transitions for changes.
/// </summary>
/// <remarks>
/// Expose a freshly constructed proxy from a computed aggregate property, and store only the underlying
/// collection in the aggregate. The update function must create a new aggregate containing the supplied
/// collection and enforce any aggregate invariants; its failures are propagated. A proxy is bound to the
/// aggregate snapshot supplied to its constructor, so subsequent changes must use the returned aggregate's
/// proxy. Null arguments are programmer errors; invalid collection operations return failures.
/// </remarks>
/// <typeparam name="TAggregate">The aggregate containing the collection.</typeparam>
/// <typeparam name="TEntity">The entity stored in the collection.</typeparam>
/// <typeparam name="TId">The entity identifier type.</typeparam>
public sealed class AggregateOrderedCollection<TAggregate, TEntity, TId> : IReadOnlyList<TEntity>
    where TAggregate : IAggregate
    where TEntity : IEntity<TId>
    where TId : IEntityId
{
    private readonly TAggregate _aggregate;
    private readonly ImmutableOrderedCollection<TEntity, TId> _entities;
    private readonly Func<TAggregate, ImmutableOrderedCollection<TEntity, TId>, Result<TAggregate>> _update;
    private readonly string _propertyName;

    /// <summary>Creates a proxy bound to an aggregate snapshot and its collection.</summary>
    public AggregateOrderedCollection(
        TAggregate aggregate,
        ImmutableOrderedCollection<TEntity, TId> entities,
        Func<TAggregate, ImmutableOrderedCollection<TEntity, TId>, Result<TAggregate>> update,
        string propertyName)
    {
        ArgumentNullException.ThrowIfNull(aggregate);
        ArgumentNullException.ThrowIfNull(entities);
        ArgumentNullException.ThrowIfNull(update);
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        _aggregate = aggregate;
        _entities = entities;
        _update = update;
        _propertyName = propertyName;
    }

    /// <summary>Gets the number of entities.</summary>
    public int Count => _entities.Count;

    /// <summary>Gets the entity at the specified position.</summary>
    public TEntity this[int index] => _entities[index];

    /// <summary>Returns whether the collection contains an equal entity.</summary>
    public bool Contains(TEntity entity) => _entities.Contains(entity);

    /// <summary>Returns the position of an equal entity, or -1 if absent.</summary>
    public int IndexOf(TEntity entity) => _entities.IndexOf(entity);

    /// <summary>Appends an entity and produces a modified transition.</summary>
    public Result<Transition<TAggregate>> Add(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (_entities.Contains(entity) || FindId(entity.Id) >= 0)
            return new OrderedCollectionFailure("An equal entity or an entity with the same ID already exists.");
        return Modified(_entities.Add(entity));
    }

    /// <summary>Replaces an entity by ID and produces a modified transition.</summary>
    public Result<Transition<TAggregate>> Replace(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (FindId(entity.Id) < 0)
            return new EntitiyNotFoundFailure<TEntity>(entity.Id);
        return Modified(_entities.Replace(entity));
    }

    /// <summary>Removes an equal entity and produces a modified transition.</summary>
    public Result<Transition<TAggregate>> Remove(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (_entities.IndexOf(entity) < 0)
            return new EntitiyNotFoundFailure<TEntity>(entity.Id);
        return Modified(_entities.Remove(entity));
    }

    /// <summary>Removes all entities and produces a modified transition.</summary>
    public Result<Transition<TAggregate>> Clear() =>
        Count == 0 ? new UnmodifiedFailure(_propertyName) : Modified(_entities.Clear());

    /// <summary>Moves an equal entity to a position and produces a reordered transition.</summary>
    public Result<Transition<TAggregate>> MoveToPosition(TEntity entity, int newPosition)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var position = _entities.IndexOf(entity);
        return position < 0
            ? new EntitiyNotFoundFailure<TEntity>(entity.Id)
            : MoveToPosition(position, newPosition);
    }

    /// <summary>Moves an entity between zero-based positions and produces a reordered transition.</summary>
    public Result<Transition<TAggregate>> MoveToPosition(int currentPosition, int newPosition)
    {
        if (currentPosition < 0 || currentPosition >= Count)
            return new OrderedCollectionFailure($"Current position {currentPosition} is outside the collection.");
        if (newPosition < 0 || newPosition >= Count)
            return new OrderedCollectionFailure($"New position {newPosition} is outside the collection.");
        if (currentPosition == newPosition)
            return new UnmodifiedFailure(_propertyName);
        return Reordered(_entities.MoveToPosition(currentPosition, newPosition));
    }

    /// <summary>Moves an equal entity to the top.</summary>
    public Result<Transition<TAggregate>> MoveToTop(TEntity entity) => MoveToPosition(entity, 0);

    /// <summary>Moves the entity at the position to the top.</summary>
    public Result<Transition<TAggregate>> MoveToTop(int currentPosition) => MoveToPosition(currentPosition, 0);

    /// <summary>Moves an equal entity to the bottom.</summary>
    public Result<Transition<TAggregate>> MoveToBottom(TEntity entity) => MoveToPosition(entity, Count - 1);

    /// <summary>Moves the entity at the position to the bottom.</summary>
    public Result<Transition<TAggregate>> MoveToBottom(int currentPosition) => MoveToPosition(currentPosition, Count - 1);

    /// <summary>Moves an equal entity up one position.</summary>
    public Result<Transition<TAggregate>> MoveUp(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var position = _entities.IndexOf(entity);
        return position < 0 ? new EntitiyNotFoundFailure<TEntity>("An equal entity") : MoveUp(position);
    }

    /// <summary>Moves the entity at the position up one position.</summary>
    public Result<Transition<TAggregate>> MoveUp(int currentPosition)
    {
        if (currentPosition < 0 || currentPosition >= Count)
            return new OrderedCollectionFailure($"Current position {currentPosition} is outside the collection.");
        return currentPosition == 0 ? new UnmodifiedFailure(_propertyName) : MoveToPosition(currentPosition, currentPosition - 1);
    }

    /// <summary>Moves an equal entity down one position.</summary>
    public Result<Transition<TAggregate>> MoveDown(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var position = _entities.IndexOf(entity);
        return position < 0 ? new EntitiyNotFoundFailure<TEntity>("An equal entity") : MoveDown(position);
    }

    /// <summary>Moves the entity at the position down one position.</summary>
    public Result<Transition<TAggregate>> MoveDown(int currentPosition)
    {
        if (currentPosition < 0 || currentPosition >= Count)
            return new OrderedCollectionFailure($"Current position {currentPosition} is outside the collection.");
        return currentPosition == Count - 1 ? new UnmodifiedFailure(_propertyName) : MoveToPosition(currentPosition, currentPosition + 1);
    }

    /// <summary>Enumerates the entities in order.</summary>
    public IEnumerator<TEntity> GetEnumerator() => _entities.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private int FindId(TId id)
    {
        for (var index = 0; index < Count; index++)
        {
            if (EqualityComparer<TId>.Default.Equals(_entities[index].Id, id))
                return index;
        }
        return -1;
    }

    private Result<Transition<TAggregate>> Modified(ImmutableOrderedCollection<TEntity, TId> entities) =>
        _update(_aggregate, entities).Map(value => Transition<TAggregate>.Modified(value));

    private Result<Transition<TAggregate>> Reordered(ImmutableOrderedCollection<TEntity, TId> entities) =>
        _update(_aggregate, entities).Map(Transition<TAggregate>.Reordered);
}
#pragma warning restore S2436