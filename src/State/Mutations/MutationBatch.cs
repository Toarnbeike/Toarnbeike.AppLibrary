namespace Toarnbeike.AppLibrary.Mutations;

/// <summary>
/// A collection of mutations that can be applied and reverted as a single operation.
/// </summary>
/// <param name="mutations">The mutations to be applied and reverted as a single operation.</param>
/// <param name="batchDescription">A brief description of the batch of mutations. Used for user-facing messages, such as undo/redo menu items.</param>
internal sealed class MutationBatch(IEnumerable<IMutation> mutations, string batchDescription) : IMutation
{
    private readonly IReadOnlyList<IMutation> _mutations = [.. mutations];

    /// <inheritdoc/>
    public string MutationDescription => batchDescription;

    /// <inheritdoc/>
    public async Task Apply()
    {
        foreach (var mutation in _mutations)
        {
            await mutation.Apply();
        }   
    }

    /// <inheritdoc/>
    public async Task Revert()
    {
        foreach (var mutation in _mutations.Reverse())
        {
            await mutation.Revert();
        }
    }
}