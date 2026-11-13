using Toarnbeike.AppLibrary.Failures;
using Toarnbeike.Optional.TestExtensions;
using Toarnbeike.Results.TestExtensions;

namespace Toarnbeike.AppLibrary.Mutations;

public class InMemoryMutationStoreTests
{
    private readonly InMemoryMutationStore _store = new();

    [Test]
    public void AddMutation_AddsMutationToStore()
    {
        var mutation = CreateEmptyMutation("Test");

        _store.RegisterMutation(mutation);

        _store.CanUndo.ShouldBeTrue();
        _store.UndoDescription.ShouldBeSome("Test");
        _store.CanRedo.ShouldBeFalse();
        _store.RedoDescription.ShouldBeNone();
    }

    [Test]
    public async Task AddMutation_ClearsRedoStack()
    {
        var mutation1 = CreateEmptyMutation("Test1");
        var mutation2 = CreateEmptyMutation("Test2");

        _store.RegisterMutation(mutation1);
        await _store.Undo();
        _store.RegisterMutation(mutation2);

        _store.CanRedo.ShouldBeFalse();
    }

    [Test]
    public async Task Undo_ShouldReturn_MethodUnavailableFailure_WhenNoMutationsToUndo()
    {
        var failure = (await _store.Undo()).ShouldBeFailureOfType<MethodUnavailableFailure>();
        failure.MethodName.ShouldBe(nameof(_store.Undo));
        failure.Reason.ShouldBe("No mutations to undo. Check CanUndo before calling Undo.");
    }

    [Test]
    public async Task Undo_Should_RevertLastMutation()
    {
        var mutationApplied = false;
        var mutationReverted = false;
        var mutation = new Mutation("Test", () =>
        {
            mutationApplied = true;
            return Task.CompletedTask;
        }, () =>
        {
            mutationReverted = true;
            return Task.CompletedTask;
        });

        _store.RegisterMutation(mutation);
        var result = await _store.Undo();

        result.ShouldBeSuccess();
        mutationApplied.ShouldBeFalse();
        mutationReverted.ShouldBeTrue();
    }

    [Test]
    public async Task Undo_Should_PushMutationToRedoStack()
    {
        var mutation = CreateEmptyMutation("Test");
        _store.RegisterMutation(mutation);

        await _store.Undo();

        _store.CanRedo.ShouldBeTrue();
        _store.RedoDescription.ShouldBeSome("Test");

        _store.CanUndo.ShouldBeFalse();
        _store.UndoDescription.ShouldBeNone();
    }

    [Test]
    public async Task Redo_ShouldReturn_MethodUnavailableFailure_WhenNoMutationsToRedo()
    {
        var failure = (await _store.Redo()).ShouldBeFailureOfType<MethodUnavailableFailure>();

        failure.MethodName.ShouldBe(nameof(_store.Redo));
        failure.Reason.ShouldBe("No mutations to redo. Check CanRedo before calling Redo.");
    }

    [Test]
    public async Task Redo_Should_ApplyLastUndoneMutation()
    {
        var mutationApplied = false;
        var mutationReverted = false;
        var mutation = new Mutation("Test", () =>
        {
            mutationApplied = true;
            return Task.CompletedTask;
        }, () =>
        {
            mutationReverted = true;
            return Task.CompletedTask;
        });

        _store.RegisterMutation(mutation);

        await _store.Undo();
        var result = await _store.Redo();

        result.ShouldBeSuccess();
        mutationApplied.ShouldBeTrue();
        mutationReverted.ShouldBeTrue();
    }

    [Test]
    public async Task Redo_Should_PushMutationToUndoStack()
    {
        var mutation = CreateEmptyMutation("Test");
        _store.RegisterMutation(mutation);
        await _store.Undo();
        await _store.Redo();

        _store.CanUndo.ShouldBeTrue();
    }

    [Test]
    public void Clear_ShouldClearUndoStack()
    {
        var mutation = CreateEmptyMutation("Test");
        _store.RegisterMutation(mutation);
        _store.Clear();
        _store.CanUndo.ShouldBeFalse();
    }

    [Test]
    public async Task Clear_ShouldClearRedoStack()
    {
        var mutation = CreateEmptyMutation("Test");
        _store.RegisterMutation(mutation);
        await _store.Undo();
        _store.Clear();
        _store.CanRedo.ShouldBeFalse();
    }

    private static Mutation CreateEmptyMutation(string description = "Test")
    {
        return new Mutation(description, () => Task.CompletedTask, () => Task.CompletedTask);
    }
}