using Toarnbeike.AppLibrary.Failures;
using Toarnbeike.AppLibrary.Transitions;

namespace Toarnbeike.AppLibrary.Entities;

public class AggregateOrderedCollectionTests
{
    private sealed record Entity(TestEntityId Id, string Name) : IEntity<TestEntityId>;

    private sealed record Aggregate(TestEntityId Id, ImmutableOrderedCollection<Entity, TestEntityId> Items) : IAggregate<TestEntityId>
    {
        public AggregateOrderedCollection<Aggregate, Entity, TestEntityId> Entities =>
            new(this, Items, static (aggregate, items) => Result.Success(aggregate with { Items = items }), nameof(Entities));
    }

    private static Transition<Aggregate> Success(Result<Transition<Aggregate>> result) => result switch
    {
        Transition<Aggregate> transition => transition,
        Failure failure => throw new InvalidOperationException(failure.Message)
    };

    private static Failure Failed(Result<Transition<Aggregate>> result) => result switch
    {
        Failure failure => failure,
        Transition<Aggregate> => throw new InvalidOperationException("Expected a failure.")
    };

    [Test]
    public void AddReplaceRemoveAndClear_ReturnModifiedSnapshots()
    {
        var first = new Entity(TestEntityId.New(), "first");
        var second = new Entity(TestEntityId.New(), "second");
        var original = new Aggregate(TestEntityId.New(), new());
        var added = Success(original.Entities.Add(first));
        var both = Success(added.Value.Entities.Add(second));
        var changed = first with { Name = "changed" };
        var replaced = Success(both.Value.Entities.Replace(changed));
        var removed = Success(replaced.Value.Entities.Remove(second));
        var cleared = Success(removed.Value.Entities.Clear());

        added.Type.ShouldBe(TransitionType.Modified);
        both.Type.ShouldBe(TransitionType.Modified);
        replaced.Type.ShouldBe(TransitionType.Modified);
        removed.Type.ShouldBe(TransitionType.Modified);
        cleared.Type.ShouldBe(TransitionType.Modified);
        original.Entities.Count.ShouldBe(0);
        added.Value.Entities.ToArray().ShouldBe(new[] { first });
        both.Value.Entities.ToArray().ShouldBe(new[] { first, second });
        replaced.Value.Entities.ToArray().ShouldBe(new[] { changed, second });
        removed.Value.Entities.ToArray().ShouldBe(new[] { changed });
        cleared.Value.Entities.Count.ShouldBe(0);
        replaced.Value.Entities.IndexOf(changed).ShouldBe(0);
        replaced.Value.Entities.Contains(second).ShouldBeTrue();
        replaced.Events.ShouldBeEmpty();
    }

    [Test]
    public void MoveOperations_ReturnReorderedTransitionsAndKeepOriginalSnapshot()
    {
        var first = new Entity(TestEntityId.New(), "first");
        var second = new Entity(TestEntityId.New(), "second");
        var third = new Entity(TestEntityId.New(), "third");
        var aggregate = new Aggregate(TestEntityId.New(), new ImmutableOrderedCollection<Entity, TestEntityId>().Add(first).Add(second).Add(third));
        var moves = new[]
        {
            Success(aggregate.Entities.MoveToPosition(first, 2)),
            Success(aggregate.Entities.MoveToPosition(0, 2)),
            Success(aggregate.Entities.MoveToTop(third)),
            Success(aggregate.Entities.MoveToTop(2)),
            Success(aggregate.Entities.MoveToBottom(first)),
            Success(aggregate.Entities.MoveToBottom(0)),
            Success(aggregate.Entities.MoveUp(third)),
            Success(aggregate.Entities.MoveUp(2)),
            Success(aggregate.Entities.MoveDown(first)),
            Success(aggregate.Entities.MoveDown(0))
        };

        foreach (var move in moves)
        {
            move.Type.ShouldBe(TransitionType.Reordered);
            move.Value.ShouldNotBeSameAs(aggregate);
            move.Events.ShouldBeEmpty();
        }
        moves[0].Value.Entities.ToArray().ShouldBe(new[] { second, third, first });
        moves[1].Value.Entities.ToArray().ShouldBe(new[] { second, third, first });
        moves[2].Value.Entities.ToArray().ShouldBe(new[] { third, first, second });
        moves[3].Value.Entities.ToArray().ShouldBe(new[] { third, first, second });
        moves[4].Value.Entities.ToArray().ShouldBe(new[] { second, third, first });
        moves[5].Value.Entities.ToArray().ShouldBe(new[] { second, third, first });
        moves[6].Value.Entities.ToArray().ShouldBe(new[] { first, third, second });
        moves[7].Value.Entities.ToArray().ShouldBe(new[] { first, third, second });
        moves[8].Value.Entities.ToArray().ShouldBe(new[] { second, first, third });
        moves[9].Value.Entities.ToArray().ShouldBe(new[] { second, first, third });
        aggregate.Entities.ToArray().ShouldBe(new[] { first, second, third });
    }

    [Test]
    public void InvalidAndUnchangedOperations_ReturnFailures()
    {
        var first = new Entity(TestEntityId.New(), "first");
        var missing = new Entity(TestEntityId.New(), "missing");
        var aggregate = new Aggregate(TestEntityId.New(), new ImmutableOrderedCollection<Entity, TestEntityId>().Add(first));
        Failed(aggregate.Entities.Add(first with { Name = "duplicate ID" })).ShouldBeOfType<OrderedCollectionFailure>();
        Failed(aggregate.Entities.Replace(missing)).ShouldBeOfType<EntitiyNotFoundFailure<Entity>>();
        Failed(aggregate.Entities.Remove(missing)).ShouldBeOfType<EntitiyNotFoundFailure<Entity>>();
        Failed(aggregate.Entities.MoveUp(missing)).ShouldBeOfType<EntitiyNotFoundFailure<Entity>>();
        Failed(aggregate.Entities.MoveDown(missing)).ShouldBeOfType<EntitiyNotFoundFailure<Entity>>();
        Failed(aggregate.Entities.MoveToPosition(missing, 0)).ShouldBeOfType<EntitiyNotFoundFailure<Entity>>();
        Failed(aggregate.Entities.MoveToPosition(-1, 0)).ShouldBeOfType<OrderedCollectionFailure>();
        Failed(aggregate.Entities.MoveToPosition(0, 1)).ShouldBeOfType<OrderedCollectionFailure>();
        Failed(aggregate.Entities.MoveUp(1)).ShouldBeOfType<OrderedCollectionFailure>();
        Failed(aggregate.Entities.MoveDown(-1)).ShouldBeOfType<OrderedCollectionFailure>();
        Failed(aggregate.Entities.MoveUp(first)).ShouldBeOfType<UnmodifiedFailure>().Property.ShouldBe(nameof(Aggregate.Entities));
        Failed(aggregate.Entities.MoveDown(first)).ShouldBeOfType<UnmodifiedFailure>();
        Failed(aggregate.Entities.MoveToPosition(0, 0)).ShouldBeOfType<UnmodifiedFailure>();
        var empty = new Aggregate(TestEntityId.New(), new());
        Failed(empty.Entities.Clear()).ShouldBeOfType<UnmodifiedFailure>();
        Failed(empty.Entities.MoveToBottom(0)).ShouldBeOfType<OrderedCollectionFailure>();
        aggregate.Entities.ToArray().ShouldBe(new[] { first });
    }

    [Test]
    public void AggregateValidationFailure_IsPropagatedWithoutCreatingATransition()
    {
        var aggregate = new Aggregate(TestEntityId.New(), new());
        var failure = new DomainFailure("Aggregate rejected the change");
        var proxy = new AggregateOrderedCollection<Aggregate, Entity, TestEntityId>(
            aggregate, aggregate.Items, (_, _) => failure, nameof(Aggregate.Entities));

        Failed(proxy.Add(new Entity(TestEntityId.New(), "first"))).ShouldBeSameAs(failure);
        aggregate.Items.Count.ShouldBe(0);
    }

    [Test]
    public void Reordering_PropagatesAggregateValidationAndSkipsItForNoOp()
    {
        var first = new Entity(TestEntityId.New(), "first");
        var second = new Entity(TestEntityId.New(), "second");
        var aggregate = new Aggregate(TestEntityId.New(), new ImmutableOrderedCollection<Entity, TestEntityId>().Add(first).Add(second));
        var failure = new DomainFailure("Reordering rejected");
        var calls = 0;
        var proxy = new AggregateOrderedCollection<Aggregate, Entity, TestEntityId>(
            aggregate, aggregate.Items, (_, _) => { calls++; return failure; }, nameof(Aggregate.Entities));

        Failed(proxy.MoveUp(0)).ShouldBeOfType<UnmodifiedFailure>();
        calls.ShouldBe(0);
        Failed(proxy.MoveUp(1)).ShouldBeSameAs(failure);
        calls.ShouldBe(1);
        aggregate.Entities.ToArray().ShouldBe(new[] { first, second });
    }
}
