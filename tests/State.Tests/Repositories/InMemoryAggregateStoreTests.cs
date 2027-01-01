using Toarnbeike.Functional.TestExtensions;

namespace Toarnbeike.AppLibrary.Repositories;

public class InMemoryAggregateStoreTests
{
    private readonly InMemoryAggregateStore _store = new();

    [Test]
    public async Task Set_ShouldAddAggregateToStore()
    {
        var aggregate = SimpleAggregate.CreateNew();

        await _store.Set(aggregate.Id, aggregate.AsOption());

        var retrievedAggregate = await _store.Get<SimpleAggregate>(aggregate.Id);
        retrievedAggregate.ShouldBeSome().Id.ShouldBe(aggregate.Id);
    }

    [Test]
    public async Task Set_ShouldUpdate_WhenAlreadyPresent()
    {
        var orginalValue = SubEntity.CreateNew("original");
        var originalAggregate = TestAggregate.CreateNew(orginalValue);

        await _store.Set(originalAggregate.Id, originalAggregate.AsOption());

        var updatedValue = SubEntity.CreateNew("updated");
        var updatedAggregate = originalAggregate with { SubEntity = updatedValue };

        await _store.Set(originalAggregate.Id, updatedAggregate.AsOption());

        var retrievedAggregate = await _store.Get<TestAggregate>(originalAggregate.Id);
        retrievedAggregate.ShouldBeSome().SubEntity.Data.ShouldBe("updated");
    }

    [Test]
    public async Task Set_ShouldRemove_WhenOptionIsNone()
    {
        var aggregate = SimpleAggregate.CreateNew();
        await _store.Set(aggregate.Id, aggregate.AsOption());
        await _store.Set<SimpleAggregate>(aggregate.Id, Option.None);

        var retrievedAggregate = await _store.Get<SimpleAggregate>(aggregate.Id);
        retrievedAggregate.ShouldBeNone();
    }

    [Test]
    public async Task Get_ShouldReturnNone_WhenAggregateTypeNotPresent()
    {
        var aggregateId = new SimpleAggregateId(Guid.NewGuid());
        var retrievedAggregate = await _store.Get<SimpleAggregate>(aggregateId);
        retrievedAggregate.ShouldBeNone();
    }

    [Test]
    public async Task Get_ShouldReturnConcreteType_WhenAggregateTypeIsPresent()
    {
        var aggregate = SimpleAggregate.CreateNew();
        await _store.Set(aggregate.Id, aggregate.AsOption());
        var retrievedAggregate = await _store.Get<SimpleAggregate>(aggregate.Id);
        retrievedAggregate.ShouldBeSome().ShouldBeOfType<SimpleAggregate>();
    }

    [Test]
    public async Task GetAll_ShouldReturnCollectionOfAggregates_WhenAggregateTypeIsPresent()
    {
        var aggregate1 = SimpleAggregate.CreateNew();
        var aggregate2 = SimpleAggregate.CreateNew();
        await _store.Set(aggregate1.Id, aggregate1.AsOption());
        await _store.Set(aggregate2.Id, aggregate2.AsOption());

        var allAggregates = (await _store.GetAll<SimpleAggregate>()).ToList();

        allAggregates.ShouldContain(aggregate1);
        allAggregates.ShouldContain(aggregate2);
    }

    [Test]
    public async Task GetAll_ShouldReturnCollectionOfConcreteType_WhenAggregateTypeIsPresent()
    {
        var aggregate1 = SimpleAggregate.CreateNew();
        var aggregate2 = SimpleAggregate.CreateNew();
        await _store.Set(aggregate1.Id, aggregate1.AsOption());
        await _store.Set(aggregate2.Id, aggregate2.AsOption());
        var allAggregates = (await _store.GetAll<SimpleAggregate>()).ToList();
        allAggregates.ForEach(agg => agg.ShouldBeOfType<SimpleAggregate>());
    }

    [Test]
    public async Task GetAll_ShouldReturnEmptyCollection_WhenAggregateTypeNotPresent()
    {
        var allAggregates = (await _store.GetAll<SimpleAggregate>()).ToList();
        allAggregates.ShouldBeEmpty();
    }

    [Test]
    public async Task SetAll_ShouldReplaceCompleteStore()
    {
        var oldSimple = SimpleAggregate.CreateNew();
        var oldTest = TestAggregate.CreateNew(SubEntity.CreateNew("old"));
        var newSimple = SimpleAggregate.CreateNew();
        var newTest = TestAggregate.CreateNew(SubEntity.CreateNew("new"));
        await _store.Set(oldSimple.Id, oldSimple.AsOption());
        await _store.Set(oldTest.Id, oldTest.AsOption());

        await _store.SetAll([newSimple, newTest]);

        (await _store.GetAll<SimpleAggregate>()).ShouldBe([newSimple]);
        (await _store.GetAll<TestAggregate>()).ShouldBe([newTest]);
        (await _store.Get<SimpleAggregate>(oldSimple.Id)).ShouldBeNone();
        (await _store.Get<TestAggregate>(oldTest.Id)).ShouldBeNone();
    }
}
