using System.Collections;

namespace Toarnbeike.AppLibrary.Entities;

public class ImmutableOrderedCollectionTests
{
    private sealed record Entity(TestEntityId Id, string Name) : IEntity<TestEntityId>;

    private static void VerifyOrder(ImmutableOrderedCollection<Entity, TestEntityId> collection, params Entity[] expected)
    {
        collection.Count.ShouldBe(expected.Length);
        collection.ToArray().ShouldBe(expected);
        for (var index = 0; index < expected.Length; index++)
        {
            collection[index].ShouldBeSameAs(expected[index]);
            collection.IndexOf(expected[index]).ShouldBe(index);
        }
    }

    [Test]
    public void AddRemoveAndClear_ReturnSnapshotsWithoutChangingPreviousCollections()
    {
        var empty = new ImmutableOrderedCollection<Entity, TestEntityId>();
        var first = new Entity(TestEntityId.New(), "first");
        var second = new Entity(TestEntityId.New(), "second");
        var third = new Entity(TestEntityId.New(), "third");
        var one = empty.Add(first);
        var two = one.Add(second);
        var three = two.Add(third);
        var removed = three.Remove(second);
        var cleared = removed.Clear();

        VerifyOrder(empty);
        VerifyOrder(one, first);
        VerifyOrder(two, first, second);
        VerifyOrder(three, first, second, third);
        VerifyOrder(removed, first, third);
        VerifyOrder(cleared);
        three.ShouldNotBeSameAs(two);
        removed.ShouldNotBeSameAs(three);
        cleared.ShouldNotBeSameAs(removed);
        three.Contains(second).ShouldBeTrue();
        removed.Contains(second).ShouldBeFalse();
        removed.IndexOf(second).ShouldBe(-1);
        three.Remove(new Entity(TestEntityId.New(), "missing")).ShouldBeSameAs(three);
        empty.Clear().ShouldBeSameAs(empty);
        Should.Throw<ArgumentException>(() => three.Add(first with { }));
        Should.Throw<ArgumentException>(() => three.Add(first with { Name = "different state" }));
        Should.Throw<ArgumentNullException>(() => three.Add(null!));
        Should.Throw<ArgumentNullException>(() => three.Remove(null!));

        var copy = new Entity[4];
        three.CopyTo(copy, 1);
        copy.Skip(1).ShouldBe(new[] { first, second, third });
        ((IEnumerable)three).Cast<Entity>().ShouldBe(new[] { first, second, third });
        ((object)three is ICollection<Entity>).ShouldBeFalse();
    }

    [Test]
    public void MoveToPosition_ReordersBothDirectionsWithoutChangingEarlierSnapshots()
    {
        var first = new Entity(TestEntityId.New(), "first");
        var second = new Entity(TestEntityId.New(), "second");
        var third = new Entity(TestEntityId.New(), "third");
        var fourth = new Entity(TestEntityId.New(), "fourth");
        var original = new ImmutableOrderedCollection<Entity, TestEntityId>().Add(first).Add(second).Add(third).Add(fourth);
        var forward = original.MoveToPosition(first, 2);
        var backward = forward.MoveToPosition(3, 0);

        VerifyOrder(original, first, second, third, fourth);
        VerifyOrder(forward, second, third, first, fourth);
        VerifyOrder(backward, fourth, second, third, first);
        forward.ShouldNotBeSameAs(original);
        backward.ShouldNotBeSameAs(forward);
        backward.MoveToPosition(1, 1).ShouldBeSameAs(backward);
        backward.MoveToPosition(first, 3).ShouldBeSameAs(backward);
    }

    [Test]
    public void ConvenienceMoves_SupportBothOverloadsAndBoundaryNoOps()
    {
        var first = new Entity(TestEntityId.New(), "first");
        var second = new Entity(TestEntityId.New(), "second");
        var third = new Entity(TestEntityId.New(), "third");
        var original = new ImmutableOrderedCollection<Entity, TestEntityId>().Add(first).Add(second).Add(third);

        VerifyOrder(original.MoveUp(third), first, third, second);
        VerifyOrder(original.MoveUp(2), first, third, second);
        VerifyOrder(original.MoveDown(first), second, first, third);
        VerifyOrder(original.MoveDown(0), second, first, third);
        VerifyOrder(original.MoveToTop(third), third, first, second);
        VerifyOrder(original.MoveToTop(2), third, first, second);
        VerifyOrder(original.MoveToBottom(first), second, third, first);
        VerifyOrder(original.MoveToBottom(0), second, third, first);
        original.MoveUp(first).ShouldBeSameAs(original);
        original.MoveUp(0).ShouldBeSameAs(original);
        original.MoveDown(third).ShouldBeSameAs(original);
        original.MoveDown(2).ShouldBeSameAs(original);
        original.MoveToTop(first).ShouldBeSameAs(original);
        original.MoveToBottom(2).ShouldBeSameAs(original);
        VerifyOrder(original, first, second, third);
    }

    [Test]
    public void InvalidMoves_ThrowWithoutChangingTheCollection()
    {
        var empty = new ImmutableOrderedCollection<Entity, TestEntityId>();
        Should.Throw<ArgumentOutOfRangeException>(() => empty.MoveToTop(0));
        Should.Throw<ArgumentOutOfRangeException>(() => empty.MoveToBottom(0));
        Should.Throw<ArgumentOutOfRangeException>(() => empty.MoveUp(0));
        Should.Throw<ArgumentOutOfRangeException>(() => empty.MoveDown(0));
        var first = new Entity(TestEntityId.New(), "first");
        var missing = new Entity(TestEntityId.New(), "missing");
        var collection = empty.Add(first);

        Should.Throw<ArgumentNullException>(() => collection.MoveToPosition(null!, 0));
        Should.Throw<ArgumentException>(() => collection.MoveToTop(missing));
        Should.Throw<ArgumentException>(() => collection.MoveToBottom(missing));
        Should.Throw<ArgumentException>(() => collection.MoveUp(missing));
        Should.Throw<ArgumentException>(() => collection.MoveDown(missing));
        Should.Throw<ArgumentOutOfRangeException>(() => collection.MoveToPosition(-1, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => collection.MoveToPosition(1, 0));
        Should.Throw<ArgumentOutOfRangeException>(() => collection.MoveToPosition(0, -1));
        Should.Throw<ArgumentOutOfRangeException>(() => collection.MoveToPosition(first, 1));
        Should.Throw<ArgumentOutOfRangeException>(() => collection.MoveToTop(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => collection.MoveToBottom(1));
        Should.Throw<ArgumentOutOfRangeException>(() => collection.MoveUp(-1));
        Should.Throw<ArgumentOutOfRangeException>(() => collection.MoveDown(1));
        VerifyOrder(collection, first);
    }

    [Test]
    public void Replace_MatchesIdPreservesPositionAndEarlierSnapshots()
    {
        var first = new Entity(TestEntityId.New(), "first");
        var second = new Entity(TestEntityId.New(), "second");
        var third = new Entity(TestEntityId.New(), "third");
        var original = new ImmutableOrderedCollection<Entity, TestEntityId>().Add(first).Add(second).Add(third);
        var replacement = second with { Name = "updated" };

        var updated = original.Replace(replacement);
        VerifyOrder(original, first, second, third);
        VerifyOrder(updated, first, replacement, third);
        updated.ShouldNotBeSameAs(original);
        var equalReplacement = replacement with { };
        var equalUpdated = updated.Replace(equalReplacement);
        equalUpdated[1].ShouldBeSameAs(equalReplacement);
        VerifyOrder(updated, first, replacement, third);
    }

    [Test]
    public void Replace_RejectsMissingAndNullEntities()
    {
        var first = new Entity(TestEntityId.New(), "first");
        var missing = new Entity(TestEntityId.New(), "missing");
        var empty = new ImmutableOrderedCollection<Entity, TestEntityId>();
        var collection = empty.Add(first);

        Should.Throw<ArgumentException>(() => empty.Replace(missing));
        Should.Throw<ArgumentException>(() => collection.Replace(missing));
        Should.Throw<ArgumentNullException>(() => collection.Replace(null!));
        VerifyOrder(empty);
        VerifyOrder(collection, first);
    }

    private sealed record Aggregate(ImmutableOrderedCollection<Entity, TestEntityId> Entities);

    [Test]
    public void CollectionSnapshots_CanBeUsedInImmutableAggregates()
    {
        var first = new Entity(TestEntityId.New(), "first");
        var second = new Entity(TestEntityId.New(), "second");
        var original = new Aggregate(new ImmutableOrderedCollection<Entity, TestEntityId>().Add(first).Add(second));
        var updated = original with { Entities = original.Entities.MoveToTop(second) };

        VerifyOrder(original.Entities, first, second);
        VerifyOrder(updated.Entities, second, first);
        updated.Entities.ShouldNotBeSameAs(original.Entities);
    }
}
