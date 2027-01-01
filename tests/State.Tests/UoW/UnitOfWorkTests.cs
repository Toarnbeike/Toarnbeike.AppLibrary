using Castle.Core.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Toarnbeike.AppLibrary.Entities;
using Toarnbeike.AppLibrary.Entities.Audits;
using Toarnbeike.AppLibrary.Events;
using Toarnbeike.AppLibrary.Mutations;
using Toarnbeike.AppLibrary.Repositories;
using Toarnbeike.AppLibrary.Services;
using Toarnbeike.AppLibrary.Transitions;

namespace Toarnbeike.AppLibrary.UoW;

public class UnitOfWorkTests
{
    private sealed record AuditedAggregate(TestAggregateId Id, AuditInfo AuditInfo)
        : IAggregate<TestAggregateId>, IAuditable<AuditedAggregate>
    {
        public AuditedAggregate WithAuditInfo(AuditInfo auditInfo) => this with { AuditInfo = auditInfo };
    }

    [Test]
    public async Task ApplyTransition_ReturnsValueStoredWithAuditMetadata()
    {
        var dataStore = new InMemoryAggregateStore();
        var now = new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var currentUserProvider = Substitute.For<ICurrentUserProvider>();
        var dateTimeProvider = Substitute.For<IDateTimeProvider>();
        currentUserProvider.UserName.Returns("test-user");
        dateTimeProvider.Now.Returns(now);
        var unitOfWork = CreateUnitOfWork(dataStore, currentUserProvider, dateTimeProvider);
        var aggregate = new AuditedAggregate(new TestAggregateId(Guid.NewGuid()), AuditInfo.Empty);

        var result = await unitOfWork.ApplyTransition(Transition<AuditedAggregate>.Created(aggregate));

        result.AuditInfo.ShouldBe(AuditInfo.Created("test-user", now));
        (await dataStore.Get<AuditedAggregate>(aggregate.Id))
            .Match(value => value, () => throw new InvalidOperationException("Stored aggregate was not found."))
            .ShouldBe(result);
    }

    [Test]
    public async Task Commit_ClearsMutationsBeforeSubsequentCommit()
    {
        var dataStore = new InMemoryAggregateStore();
        var mutationStore = Substitute.For<IMutationStore>();
        var unitOfWork = CreateUnitOfWork(dataStore, mutationStore: mutationStore);
        var aggregate = SimpleAggregate.CreateNew();
        await unitOfWork.ApplyTransition(Transition<SimpleAggregate>.Created(aggregate));

        (await unitOfWork.Commit("Create")).TryGetFailure(out _).ShouldBeFalse();
        (await unitOfWork.Commit("No changes")).TryGetFailure(out _).ShouldBeFalse();

        mutationStore.Received(1).RegisterMutation(Arg.Any<IMutation>());
    }

    private static UnitOfWork CreateUnitOfWork(
        IAggregateStore dataStore,
        ICurrentUserProvider? currentUserProvider = null,
        IDateTimeProvider? dateTimeProvider = null,
        IMutationStore? mutationStore = null)
    {
        currentUserProvider ??= Substitute.For<ICurrentUserProvider>();
        dateTimeProvider ??= Substitute.For<IDateTimeProvider>();

        return new UnitOfWork(
            dataStore,
            mutationStore ?? Substitute.For<IMutationStore>(),
            currentUserProvider,
            dateTimeProvider,
            Substitute.For<IEventDispatcher>(),
            NullLogger<UnitOfWork>.Instance);
    }
}
