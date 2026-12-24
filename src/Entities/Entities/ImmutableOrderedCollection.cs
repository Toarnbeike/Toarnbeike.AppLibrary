using System.Collections;
using System.Collections.Immutable;

namespace Toarnbeike.AppLibrary.Entities;

/// <summary>
/// An immutable, zero-based sequence of entities whose order belongs to the collection.
/// </summary>
/// <remarks>
/// Operations return a new collection when the contents or order change, and return the
/// current instance for a no-op. Entities are not copied; they must themselves be
/// immutable for the collection to be a fully immutable snapshot. Entity membership
/// uses the default equality comparer. Equal entities and entities with duplicate IDs
/// cannot be added. Replacement matches by ID, preserves position, and returns a new
/// snapshot even if the replacement compares equal to the existing entity.
/// Positions outside the collection throw <see cref="ArgumentOutOfRangeException"/>;
/// moving or replacing an entity not in the collection throws <see cref="ArgumentException"/>.
/// </remarks>
/// <typeparam name="TEntity">The type of entity stored in the collection.</typeparam>
/// <typeparam name="TId">The type of the entity identifier.</typeparam>
public sealed class ImmutableOrderedCollection<TEntity, TId> : IReadOnlyList<TEntity>
    where TEntity : IEntity<TId>
    where TId : IEntityId
{
    private readonly ImmutableList<TEntity> _entities;

    /// <summary>Creates an empty collection.</summary>
    public ImmutableOrderedCollection() : this([])
    {
    }

    private ImmutableOrderedCollection(ImmutableList<TEntity> entities) => _entities = entities;

    /// <summary>Gets the number of entities in the collection.</summary>
    public int Count => _entities.Count;

    /// <summary>Gets the entity at the specified zero-based position.</summary>
    public TEntity this[int index] => _entities[index];

    /// <summary>Returns a collection with the entity appended.</summary>
    public ImmutableOrderedCollection<TEntity, TId> Add(TEntity item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (_entities.Contains(item) || FindId(item.Id) >= 0)
            throw new ArgumentException("The entity or its ID is already in the collection.", nameof(item));

        return [with(_entities.Add(item))];
    }

    /// <summary>Returns a collection with the entity of the same ID replaced at its current position.</summary>
    /// <exception cref="ArgumentNullException">The replacement is null.</exception>
    /// <exception cref="ArgumentException">No entity with the replacement's ID exists in the collection.</exception>
    public ImmutableOrderedCollection<TEntity, TId> Replace(TEntity item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var index = FindId(item.Id);
        if (index < 0)
            throw new ArgumentException("No entity with the same ID is in the collection.", nameof(item));

        return [with(_entities.SetItem(index, item))];
    }

    /// <summary>Returns a collection without the entity, or this instance if it is absent.</summary>
    public ImmutableOrderedCollection<TEntity, TId> Remove(TEntity item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var index = _entities.IndexOf(item);
        return index < 0 ? this : [with(_entities.RemoveAt(index))];
    }

    /// <summary>Returns an empty collection.</summary>
    public ImmutableOrderedCollection<TEntity, TId> Clear() => Count == 0 ? this : [];

    /// <summary>Determines whether an equal entity is present.</summary>
    public bool Contains(TEntity item) => _entities.Contains(item);

    /// <summary>Returns the zero-based position of an equal entity, or -1 if absent.</summary>
    public int IndexOf(TEntity item) => _entities.IndexOf(item);

    /// <summary>Copies the entities in order to the specified array.</summary>
    public void CopyTo(TEntity[] array, int arrayIndex) => _entities.CopyTo(array, arrayIndex);

    /// <summary>Returns a collection with the entity moved to the specified position.</summary>
    public ImmutableOrderedCollection<TEntity, TId> MoveToPosition(TEntity entity, int newPosition) =>
        MoveToPosition(GetPosition(entity), newPosition);

    /// <summary>Returns a collection with the entity at the current position moved to the new position.</summary>
    public ImmutableOrderedCollection<TEntity, TId> MoveToPosition(int currentPosition, int newPosition)
    {
        ValidatePosition(currentPosition, nameof(currentPosition));
        ValidatePosition(newPosition, nameof(newPosition));
        if (currentPosition == newPosition)
            return this;

        var entity = _entities[currentPosition];
        return [with(_entities.RemoveAt(currentPosition).Insert(newPosition, entity))];
    }

    /// <summary>Returns a collection with the entity moved to the top.</summary>
    public ImmutableOrderedCollection<TEntity, TId> MoveToTop(TEntity entity) => MoveToPosition(entity, 0);

    /// <summary>Returns a collection with the entity at the current position moved to the top.</summary>
    public ImmutableOrderedCollection<TEntity, TId> MoveToTop(int currentPosition) => MoveToPosition(currentPosition, 0);

    /// <summary>Returns a collection with the entity moved to the bottom.</summary>
    public ImmutableOrderedCollection<TEntity, TId> MoveToBottom(TEntity entity) => MoveToPosition(entity, Count - 1);

    /// <summary>Returns a collection with the entity at the current position moved to the bottom.</summary>
    public ImmutableOrderedCollection<TEntity, TId> MoveToBottom(int currentPosition) => MoveToPosition(currentPosition, Count - 1);

    /// <summary>Returns a collection with the entity moved up one position, if possible.</summary>
    public ImmutableOrderedCollection<TEntity, TId> MoveUp(TEntity entity) => MoveUp(GetPosition(entity));

    /// <summary>Returns a collection with the entity at the current position moved up one position, if possible.</summary>
    public ImmutableOrderedCollection<TEntity, TId> MoveUp(int currentPosition)
    {
        ValidatePosition(currentPosition, nameof(currentPosition));
        return currentPosition == 0 ? this : MoveToPosition(currentPosition, currentPosition - 1);
    }

    /// <summary>Returns a collection with the entity moved down one position, if possible.</summary>
    public ImmutableOrderedCollection<TEntity, TId> MoveDown(TEntity entity) => MoveDown(GetPosition(entity));

    /// <summary>Returns a collection with the entity at the current position moved down one position, if possible.</summary>
    public ImmutableOrderedCollection<TEntity, TId> MoveDown(int currentPosition)
    {
        ValidatePosition(currentPosition, nameof(currentPosition));
        return currentPosition == Count - 1 ? this : MoveToPosition(currentPosition, currentPosition + 1);
    }

    /// <summary>Enumerates the entities in order.</summary>
    public IEnumerator<TEntity> GetEnumerator() => _entities.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private int FindId(TId id) => _entities.FindIndex(entity => EqualityComparer<TId>.Default.Equals(entity.Id, id));

    private int GetPosition(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var position = _entities.IndexOf(entity);
        if (position < 0)
            throw new ArgumentException("The entity is not in the collection.", nameof(entity));
        return position;
    }

    private void ValidatePosition(int position, string parameterName)
    {
        if (position < 0 || position >= Count)
            throw new ArgumentOutOfRangeException(parameterName);
    }
}
