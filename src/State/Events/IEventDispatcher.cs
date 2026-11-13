using Toarnbeike.Results;

namespace Toarnbeike.AppLibrary.Events;

public interface IEventDispatcher
{
    Task<Result> Dispatch(IDomainEvent @event);
}