using Microsoft.Extensions.DependencyInjection;
using Toarnbeike.AppLibrary.DependencyInjection;

namespace Toarnbeike.AppLibrary.Events;

public class EventDispatcherScopeTests
{
    [Test]
    public void AddStateManagement_RegistersDispatcherAsScoped()
    {
        var services = new ServiceCollection();

        services.AddStateManagement();

        services.Single(descriptor => descriptor.ServiceType == typeof(IEventDispatcher))
            .Lifetime.ShouldBe(ServiceLifetime.Scoped);
        services.Single(descriptor => descriptor.ServiceType == typeof(EventHandlerFactory))
            .Lifetime.ShouldBe(ServiceLifetime.Scoped);
    }

    [Test]
    public async Task Dispatch_UsesHandlerFromCurrentScope()
    {
        var services = new ServiceCollection();
        services.AddStateManagement();
        services.AddScoped<ScopeMarker>();
        services.AddScoped<IDomainEventHandler<TestDomainEvent>, TestDomainEventHandler>();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        using var scope = provider.CreateScope();
        var marker = scope.ServiceProvider.GetRequiredService<ScopeMarker>();

        var result = await scope.ServiceProvider
            .GetRequiredService<IEventDispatcher>()
            .Dispatch(new TestDomainEvent());

        result.TryGetFailure(out _).ShouldBeFalse();
        TestDomainEventHandler.LastMarker.ShouldBeSameAs(marker);
    }

    private sealed record TestDomainEvent : IDomainEvent;

    private sealed class ScopeMarker;

    private sealed class TestDomainEventHandler(ScopeMarker marker) : IDomainEventHandler<TestDomainEvent>
    {
        public static ScopeMarker? LastMarker { get; private set; }

        public Task<Result> Handle(TestDomainEvent @event)
        {
            LastMarker = marker;
            return Task.FromResult(Result.Success());
        }
    }
}
