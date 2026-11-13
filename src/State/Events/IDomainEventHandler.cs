using Toarnbeike.Results;

namespace Toarnbeike.AppLibrary.Events;

public interface IDomainEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task<Result> Handle(TEvent @event);
}