#pragma warning disable S3011
using System.Reflection;
using Toarnbeike.Results;

namespace Toarnbeike.AppLibrary.Events;

internal sealed class EventDispatcher(EventHandlerFactory handlerFactory) : IEventDispatcher
{
    public async Task<Result> Dispatch(IDomainEvent @event)
    {
        var method = typeof(EventDispatcher)
            .GetMethod(nameof(DispatchDomainEvent), BindingFlags.NonPublic | BindingFlags.Instance)!
            .MakeGenericMethod(@event.GetType());
        return await (Task<Result>)method.Invoke(this, [@event])!;
    }

    private async Task<Result> DispatchDomainEvent<TEvent>(TEvent domainEvent)
    where TEvent : IDomainEvent
    {
        var handlers = handlerFactory.GetDomainEventHandlers<TEvent>();
        // Domain events are handled sequential
        foreach (var handler in handlers)
        {
            var result = await handler.Handle(domainEvent);
            if (result.TryGetFailure(out var failure))
            {
                return failure;
            }
        }

        return Result.Success();
    }
}
