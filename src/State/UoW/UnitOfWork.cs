using Microsoft.Extensions.Logging;
using Toarnbeike.AppLibrary.Entities;
using Toarnbeike.AppLibrary.Entities.Audits;
using Toarnbeike.AppLibrary.Events;
using Toarnbeike.AppLibrary.Mutations;
using Toarnbeike.AppLibrary.Repositories;
using Toarnbeike.AppLibrary.Services;
using Toarnbeike.AppLibrary.Transitions;

namespace Toarnbeike.AppLibrary.UoW;

internal sealed partial class UnitOfWork(
    IAggregateStore dataStore,
    IMutationStore mutationStore,
    ICurrentUserProvider currentUserProvider,
    IDateTimeProvider dateTimeProvider,
    IEventDispatcher eventDispatcher,
    ILogger<UnitOfWork> logger) : IUnitOfWork
{
    private readonly List<IMutation> _mutations = [];
    private readonly Queue<IDomainEvent> _domainEvents = [];

    public async Task<TAggregate> ApplyTransition<TAggregate>(Transition<TAggregate> transition) where TAggregate : IAggregate
    {
        var id = transition.Value.EntityId;

        var (previous, current) = transition.Type switch
        {
            TransitionType.Created => ApplyCreated(transition.Value),
            TransitionType.Modified => await ApplyModified(transition.Value),
            TransitionType.Deleted => ApplyDeleted(transition.Value),
            TransitionType.Reordered => await ApplyReordered(transition.Value),
            _ => throw new ArgumentOutOfRangeException(nameof(transition), "Unknown transition type")
        };

        var mutation = new Mutation(
            $"Applying transition {transition.Type} to {id}",
            ApplyAction: () => dataStore.Set(id, current),
            RevertAction: () => dataStore.Set(id, previous));
        
        LogApply(transition.Type, id, currentUserProvider.UserName);

        await mutation.Apply();
        _mutations.Add(mutation);

        foreach (var @event in transition.Events)
        {
            _domainEvents.Enqueue(@event);
        }

        return current.Match(
            whenSome: value => value,
            whenNone: () => transition.Value);
    }

    public async Task<Result> Commit(string mutationDescription)
    {
        try
        {
            var dispatchResult = await DispatchDomainEvents();
            if (dispatchResult.TryGetFailure(out var failure))
            {
                await Rollback();
                LogFailure("Domain event dispatch failure during commit", failure);
                return failure;
            }

            if (_mutations.Count > 0)
            {
                var batch = new MutationBatch(_mutations, mutationDescription);
                mutationStore.RegisterMutation(batch);
            }

            _mutations.Clear();
            LogCommit(mutationDescription);
            return Result.Success();
        }
        catch (Exception ex)
        {
            await Rollback();
            var failure = new ExceptionFailure(ex);
            LogFailure("Exception during commit", failure);
            return failure;
        }
    }

    public async Task Rollback()
    {
        foreach (var mutation in _mutations.AsEnumerable().Reverse())
        {
            await mutation.Revert();
        }

        _mutations.Clear();
        _domainEvents.Clear();
    }

    private async Task<Result> DispatchDomainEvents()
    {
        while (_domainEvents.TryDequeue(out var domainEvent))
        {
            var eventResult = await eventDispatcher.Dispatch(domainEvent);
            if (eventResult.TryGetFailure(out var failure))
            {
                return failure;
            }
        }

        return Result.Success();
    }

    private (Option<TAggregate> previous, Option<TAggregate> current) ApplyCreated<TAggregate>(TAggregate created)
    where TAggregate : IAggregate
    {
        if (created is IAuditable<TAggregate> auditable)
        {
            created = auditable.WithAuditInfo(AuditInfo.Created(currentUserProvider.UserName, dateTimeProvider.Now));
        }

        return (Option.None, created);
    }

    private async Task<(Option<TAggregate> previous, Option<TAggregate> current)> ApplyModified<TAggregate>(TAggregate modified)
        where TAggregate : IAggregate
    {
        var previous = await dataStore.Get<TAggregate>(modified.EntityId);
        if (modified is IAuditable<TAggregate> auditable)
        {
            modified = auditable.WithAuditInfo(auditable.AuditInfo.WithLastModified(currentUserProvider.UserName, dateTimeProvider.Now));
        }

        return (previous, modified);
    }

    private (Option<TAggregate> previous, Option<TAggregate> current) ApplyDeleted<TAggregate>(TAggregate beforeDeletion)
        where TAggregate : IAggregate
    {
        Option<TAggregate> deleted = beforeDeletion is ISoftDeletable<TAggregate> softDeletable
            ? softDeletable.WithSoftDeleteInfo(new SoftDeleteInfo(true, currentUserProvider.UserName, Option.Some(dateTimeProvider.Now)))
            : Option.None;

        return (beforeDeletion, deleted);
    }

    private async Task<(Option<TAggregate> previous, Option<TAggregate> current)> ApplyReordered<TAggregate>(TAggregate reordered)
        where TAggregate : IAggregate
    {
        var previous = await dataStore.Get<TAggregate>(reordered.EntityId);
        return (previous, reordered);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying {transitionType} to entity {entityId} by user {userName}")]
    private partial void LogApply(TransitionType transitionType, IEntityId entityId, string userName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Committing mutation batch: {description}")]
    private partial void LogCommit(string description);

    [LoggerMessage(Level = LogLevel.Error, Message = "Failure while {method}: {failure}")]
    private partial void LogFailure(string method, Failure failure);
}