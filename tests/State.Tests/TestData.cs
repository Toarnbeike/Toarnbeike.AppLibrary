using Toarnbeike.AppLibrary.Entities;
using Toarnbeike.AppLibrary.Repositories;
using Toarnbeike.AppLibrary.Snapshots;
using Toarnbeike.Results;

namespace Toarnbeike.AppLibrary;

public readonly record struct TestAggregateId(Guid Value) : IEntityId;
public sealed record TestAggregate(TestAggregateId Id, SubEntity SubEntity) : IAggregate<TestAggregateId>
{
    public static TestAggregate CreateNew(SubEntity subEntity) => new(new TestAggregateId(Guid.NewGuid()), subEntity);
}

public readonly record struct SubEntityId(Guid Value) : IEntityId;

public sealed record SubEntity(SubEntityId Id, string Data) : IEntity<SubEntityId>
{
    public static SubEntity CreateNew(string data) => new(new SubEntityId(Guid.NewGuid()), data);
}

public interface ITestAggregateRepository : IRepository<TestAggregate, TestAggregateId>;
public sealed class TestAggregateRepository(IAggregateStore store) : Repository<TestAggregate, TestAggregateId>(store), ITestAggregateRepository;

public sealed class TestSnapshotStore : ISnapshotStore
{
    public string GetLatestState() => "Latest state";
    public string GetState(string identifier) => "Latest state";
    public IEnumerable<string> GetAvailableIdentifiers() => ["Latest state"];

    public Task<Result> Read(string state, IAggregateStore aggregateStore) => Task.FromResult(Result.Success());
    public Task<Result> WriteAll(IAggregateStore aggregateStore) => Task.FromResult(Result.Success());
}

public readonly record struct SimpleAggregateId(Guid Value) : IEntityId;

public sealed record SimpleAggregate(SimpleAggregateId Id) : IAggregate<SimpleAggregateId>
{
    public static SimpleAggregate CreateNew() => new(new SimpleAggregateId(Guid.NewGuid()));
}