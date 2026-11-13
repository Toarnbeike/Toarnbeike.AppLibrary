# Toarnbeike.AppLibrary
Library project to ease development of applications with immutable domains and vertical slice architecture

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
	- Snapshot management for aggregates, including mapping, migrations, and dependency injection registration.
	- Application state management, including loading, saving, and tracking initialization and modification status.
	- Mutations, with an in memory mutation store and batching support.
	- Read repositories for aggregates, backed by loaded snapshots.

- `JsonPersistence` library with:
	- JSON persistence for snapshots, with support for zipped files.
	- Dependency injection registration for JSON persistence.
