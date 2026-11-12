using Toarnbeike.AppLibrary.Repositories;
using Toarnbeike.AppLibrary.TicketApp.Projects;

namespace Toarnbeike.AppLibrary.TicketApp.WorkItems.Repositories;

/// <inheritdoc/>
internal sealed class WorkItemRepository(IAggregateStore dataStore) : Repository<WorkItem, WorkItemId>(dataStore), IWorkItemRepository
{
    /// <inheritdoc/>
    public async Task<IEnumerable<WorkItem>> GetByProjectId(ProjectId projectId) =>
        (await GetAll()).Where(workItem => workItem.ProjectId == projectId);

    /// <inheritdoc/>
    public async Task<IEnumerable<TWorkItem>> GetAll<TWorkItem>() where TWorkItem : WorkItem =>
        (await GetAll()).OfType<TWorkItem>();
}