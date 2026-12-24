#pragma warning disable S2436
using Microsoft.Extensions.DependencyInjection;
using Toarnbeike.AppLibrary.Entities;
using Toarnbeike.AppLibrary.Events;
using Toarnbeike.AppLibrary.Mutations;
using Toarnbeike.AppLibrary.Repositories;
using Toarnbeike.AppLibrary.Snapshots;
using Toarnbeike.AppLibrary.State;
using Toarnbeike.AppLibrary.UoW;

namespace Toarnbeike.AppLibrary.DependencyInjection;

public static class DependencyInjectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Add state management services to the dependency injection container, including the aggregate store, mutation store, and snapshot registry.
        /// </summary>
        /// <returns>The current service collection.</returns>
        public IServiceCollection AddStateManagement()
        {
            services.AddSingleton<IApplicationStateManager, ApplicationStateManager>();
            services.AddSingleton<IAggregateStore, InMemoryAggregateStore>();
            services.AddSingleton<IMutationStore, InMemoryMutationStore>();
            services.AddUnitOfWork();
            return services;
        }

        /// <summary>
        /// Registers <see cref="IRepository{TAggregate, TId}"/> with its default <see cref="Repository{TAggregate, TId}"/> implementation.
        /// </summary>
        /// <typeparam name="TAggregate">The aggregate root type handled by the repository.</typeparam>
        /// <typeparam name="TId">The identifier type of the aggregate root.</typeparam>
        /// <returns>The current service collection.</returns>
        public IServiceCollection AddRepository<TAggregate, TId>()
            where TAggregate : IAggregate<TId>
            where TId : IEntityId
        {
            services.AddScoped<IRepository<TAggregate, TId>, Repository<TAggregate, TId>>();
            return services;
        }

        /// <summary>
        /// Registers a specific interface <typeparamref name="TRepositoryInterface"/> as repository for the <typeparamref name="TAggregate"/>.
        /// Also registers <see cref="IRepository{TAggregate, TId}"/> with the provided specific implemenation <typeparamref name="TRepositoryImplementation"/> for the aggregate, 
        /// allowing for requesting the default interface where no specific interface methods are required.
        /// </summary>
        /// <typeparam name="TAggregate">The aggregate root type handled by the repository.</typeparam>
        /// <typeparam name="TId">The identifier type of the aggregate root.</typeparam>
        /// <typeparam name="TRepositoryInterface">The specific repository interface type.</typeparam>
        /// <typeparam name="TRepositoryImplementation">The specific repository implementation type.</typeparam>
        /// <returns>The current service collection.</returns>
        public IServiceCollection AddRepository<TAggregate, TId, TRepositoryInterface, TRepositoryImplementation>()
            where TAggregate : IAggregate<TId>
            where TId : IEntityId
            where TRepositoryInterface : class, IRepository<TAggregate, TId>
            where TRepositoryImplementation : class, TRepositoryInterface
        {
            services.AddScoped<TRepositoryInterface, TRepositoryImplementation>();
            services.AddScoped<IRepository<TAggregate, TId>>(sp => sp.GetRequiredService<TRepositoryInterface>());
            return services;
        }

        private void AddUnitOfWork()
        {
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddSingleton<IEventDispatcher, EventDispatcher>();
            services.AddSingleton<EventHandlerFactory>();
        }
    }
}
#pragma warning restore S2436