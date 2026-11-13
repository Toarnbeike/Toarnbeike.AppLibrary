using Microsoft.Extensions.DependencyInjection;

namespace Toarnbeike.AppLibrary.Events;

internal sealed class EventHandlerFactory(IServiceProvider serviceProvider)
{
    public IEnumerable<IDomainEventHandler<TEvent>> GetDomainEventHandlers<TEvent>()
        where TEvent : IDomainEvent
    {
        return serviceProvider.GetServices<IDomainEventHandler<TEvent>>();
    }
}
