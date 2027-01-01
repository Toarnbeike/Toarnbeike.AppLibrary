# Toarnbeike.AppLibrary
Library project to ease development of applications with immutable domains and vertical slice architecture

For developer-oriented use cases, flows, and known limitations, see the
[functional documentation](docs/functional/README.md).

- `Core` library with:
	- Extensions for DateTime, Linq and formatting Type Names.
	- Application services `IDateTimeProvider` and `ICurrentUserProvider` with default implementations and default DI registration call.
	- Extensions for `OptionsBuilder<T>` to add data annotation validation for nested option values.
	- Extensions for `IServiceCollection` to replace all registrations and to register all implementations of a given interface type.
	- Application failures for unexpected situations.

- `Entities` library with:
	- Entity interfaces, with auditing support and strongly typed IDs, 
	- Transitions for immutable domain objects, with extensions.
	- Domain failures with extensions
	- DomainEvents

- `State` library with:
	- Application state management for loading and saving through an externally provided snapshot store.
	- Mutations, with an in-memory mutation store, undo/redo, and batching support.
	- Read repositories for aggregates, backed by the in-memory aggregate store.
	- Units of work and sequential domain-event dispatch.

	> The standard in-memory aggregate and mutation stores are designed for one
	> active application/user at a time. They do not provide concurrency control,
	> multi-user isolation, or tenant isolation. Applications with those
	> requirements must supply or compose suitable state-management infrastructure.
	> Loading a snapshot replaces the complete in-memory aggregate store. The
	> snapshot provider must therefore collect every aggregate type and call
	> `SetAll` once, rather than loading aggregate types separately.
	> Domain event dispatch is scoped and sequential. `Commit` must be awaited
	> before the operation's dependency-injection scope is closed.

- `JsonPersistence` library with:
	- JSON persistence for snapshots, with support for zipped files.
	- Dependency injection registration for JSON persistence.

## Ordered entities in an immutable aggregate

Store an `ImmutableOrderedCollection<TEntity, TId>` in the aggregate and expose a
computed `AggregateOrderedCollection` proxy. Supply a function that creates the new
aggregate and validates its invariants:

```csharp
public sealed record Project(ProjectId Id, ImmutableOrderedCollection<TaskItem, TaskId> Items)
	: IAggregate<ProjectId>
{
	public AggregateOrderedCollection<Project, TaskItem, TaskId> Tasks =>
		new(this, Items,
			static (project, items) => Result.Success(project with { Items = items }),
			nameof(Tasks));
}
```

`project.Tasks.Add(item)` returns a `Result<Transition<Project>>`. Add, replace,
remove and clear produce modified transitions; move operations produce reordered
transitions. Invalid operations and unchanged moves return failures. The update
function can return a failure to enforce aggregate invariants; transitions contain no
new domain events unless the caller adds them. Keep only the underlying collection in
aggregate state and use the returned aggregate for subsequent operations: a proxy is
bound to the snapshot from which it was obtained.
