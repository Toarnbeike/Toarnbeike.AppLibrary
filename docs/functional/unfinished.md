# Unfinished work and limitations

This section records concrete gaps and important constraints observed in the
current source. It is not a roadmap or a claim that every item has an agreed
solution. The application developer should assess these before production use.

## JSON ZIP store integration

`AddJsonZipPersistence()` registers a reader, writer, JSON options and snapshot
registry, but not `ISnapshotStore`; `AddStateManagement()` requires an
`ISnapshotStore` to construct the state manager. The supplied
`JsonZipSnapshotStore` is internal, so an external application cannot register
it directly. The application must supply its own store or the library must expose
and register the supplied implementation. The store also requires an
`IApplicationConfiguration` and a clock provider.

The existing [JSON dependency injection tests](../../tests/JsonPersistence.Tests/DependencyInjectionExtensionsTests.cs)
expect registrations that are absent from the current
[JSON registration](../../src/Persistence.Json/DependencyInjectionExtensions.cs).

## Loading multiple aggregate types

The [snapshot definition](../../src/Persistence/Snapshots/Implementation/SnapshotDefinition.cs)
loads each aggregate type through `SetAll`. The default
[in-memory aggregate store](../../src/State/Repositories/InMemoryAggregateStore.cs)
clears the entire store on every `SetAll`, not just the type being loaded. As a
result, loading snapshots for multiple aggregate types can discard types loaded
earlier. Do not rely on multi-aggregate restoration until this is addressed.

## First run and persistence errors

The [JSON store](../../src/Persistence.Json/Persistence/JsonZipSnapshotStore.cs)
selects the latest file with `Directory.EnumerateFiles(...).First()`. A missing
directory or an empty directory therefore throws before a result is returned;
there is no built-in first-run initialization flow. The application needs an
explicit initialization and error-handling strategy.

ZIP filenames have second-level timestamp precision; multiple saves in the same
second target the same name. The writer returns failures for file errors.
`DirectJsonZipStorageBuilder.SaveZip`, intended for direct snapshot creation
such as migrations, discards the writer's result, so callers cannot rely on its
completion alone to establish that the write succeeded.
See [writer](../../src/Persistence.Json/Persistence/JsonZipSnapshotWriter.cs) and
[direct builder](../../src/Persistence.Json/Utilities/DirectJsonZipStorageBuilder.cs).

## Web request isolation and event handlers

`AddStateManagement()` registers the aggregate store, mutation history and state
manager as singletons. The in-memory store uses ordinary dictionaries and the
history uses stacks without synchronization. Concurrent requests, multiple users,
and tenants therefore need an explicit isolation and concurrency design; the
library does not provide one.

Transitions are applied before commit, so another operation can potentially
observe uncommitted changes. A rollback reverses recorded in-memory mutations,
not arbitrary side effects in handlers. The event dispatcher and its factory are
singletons and resolve handlers from the provider captured by the factory;
scoped web dependencies in handlers are therefore not safely request-scoped by
this infrastructure. Also, the unit of work retains its mutation list after a
successful commit, and registered batches reference that list. Reusing the same
instance for further transitions, commits, or rollback can therefore change
previously registered history. Treat one unit of work as one operation and
design external effects and failure recovery explicitly.

See [registrations](../../src/State/DependencyInjection/DependencyInjectionExtensions.cs),
[unit of work](../../src/State/UoW/UnitOfWork.cs) and
[handler factory](../../src/State/Events/EventHandlerFactory.cs).

## State and history limitations

The state manager computes `IsModified` directly from `CanUndo`. It indicates
whether there is undo history, rather than comparing current data with the last
saved snapshot. In particular, undoing all changes leaves redo history but
reports `IsModified = false`. Save and load clear both histories on success;
the application should not treat these flags as a general-purpose durable-change
or concurrency mechanism.

The unit of work updates audit metadata in the value stored in the aggregate
store, but `ApplyTransition` returns the original transition value. Code needing
the stored audited value should not assume the returned value contains those
updates. See [state manager](../../src/State/State/ApplicationStateManager.cs)
and [unit of work](../../src/State/UoW/UnitOfWork.cs).

## Public document generation

The letter and label implementations exist but are internal, with no public
factory or export entry point in the Documents project. Public context and
configuration types alone do not provide an external consumer with a complete
PDF generation flow. QuestPDF licensing and host-specific delivery of generated
files also remain the application's responsibility once an integration exists.
See [letter document](../../src/Documents/Letters/LetterDocument.cs) and
[label document](../../src/Documents/Labels/LabelDocument.cs).

## Web application and examples

The library does not implement web routing, UI, authentication, authorization,
per-user identity, tenancy, deployment, or a complete example application. The
system current-user provider obtains the operating-system user, not the web
request's authenticated identity. These are integration responsibilities, not
features to infer from the domain interfaces. The
[changelog](../../CHANGELOG.md) mentions a TicketApp example, but no such
application is present in the current repository.
