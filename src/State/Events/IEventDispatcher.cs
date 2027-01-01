namespace Toarnbeike.AppLibrary.Events;

/// <summary>
/// Dispatches a domain event sequentially to all registered handlers.
/// </summary>
/// <remarks>
/// Dispatch belongs to the current operation's dependency-injection scope and
/// completes only after every handler has been awaited.
/// </remarks>
public interface IEventDispatcher
{
    /// <summary>
    /// Dispatches an event and awaits all handlers in registration order.
    /// </summary>
    Task<Result> Dispatch(IDomainEvent @event);
}