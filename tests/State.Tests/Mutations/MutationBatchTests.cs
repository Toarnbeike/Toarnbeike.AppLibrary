namespace Toarnbeike.AppLibrary.Mutations;

public class MutationBatchTests
{
    private readonly List<string> _appliedActions = [];
    private readonly List<string> _revertedActions = [];

    [Test]
    public async Task MutationBatch_Apply_CallsActionsInOrder()
    {
        var mutation1 = CreateMutation(1);
        var mutation2 = CreateMutation(2);

        var batch = new MutationBatch([mutation1, mutation2], "Batch");
        await batch.Apply();
        _appliedActions.ShouldBe(["Mutation1 Applied", "Mutation2 Applied"]);
        batch.MutationDescription.ShouldBe("Batch");
    }

    [Test]
    public async Task MutationBatch_Revert_CallsActionsInReverseOrder()
    {
        var mutation1 = CreateMutation(1);
        var mutation2 = CreateMutation(2);

        var batch = new MutationBatch([mutation1, mutation2], "Batch");

        await batch.Revert();
        _revertedActions.ShouldBe(["Mutation2 Reverted", "Mutation1 Reverted"]);
    }

    [Test]
    public async Task MutationBatch_CopiesMutations_WhenBatchIsRegistered()
    {
        var mutations = new List<IMutation> { CreateMutation(1) };
        var batch = new MutationBatch(mutations, "Batch");

        mutations.Clear();
        await batch.Apply();

        _appliedActions.ShouldBe(["Mutation1 Applied"]);
    }

    private Mutation CreateMutation(int index)
    {
        return new Mutation($"Mutation{index}",
            () => Apply($"Mutation{index} Applied"),
            () => Revert($"Mutation{index} Reverted"));
    }

    private Task Apply(string action)
    {
        _appliedActions.Add(action);
        return Task.CompletedTask;
    }

    private Task Revert(string action)
    {
        _revertedActions.Add(action);
        return Task.CompletedTask;
    }
}
