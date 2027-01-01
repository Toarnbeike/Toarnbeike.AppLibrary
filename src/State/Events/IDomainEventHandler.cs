namespace Toarnbeike.AppLibrary.Events;

/// <summary>
/// Handles a domain event synchronously within the unit-of-work operation.
/// </summary>
/// <remarks>
/// Handlers may depend on scoped services. They are resolved from and executed
/// within the same dependency-injection scope as the unit of work.
/// </remarks>
public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task<Result> Handle(TEvent @event);
}