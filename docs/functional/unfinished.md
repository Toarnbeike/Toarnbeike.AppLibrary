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
currently loads each aggregate type through `SetAll`. The default
[in-memory aggregate store](../../src/State/Repositories/InMemoryAggregateStore.cs)
intentionally clears and replaces the entire store on `SetAll`; `SetAll` accepts
all aggregate types in one complete snapshot. A persistence implementation must
therefore compose all snapshot definitions into one aggregate collection and load
that collection with a single `SetAll` call. The current per-definition loading
flow needs to be adapted before multi-aggregate restoration can be used.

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

## Unit of work and event handlers

Transitions are applied before commit, so another operation can potentially
observe uncommitted changes. A rollback reverses recorded in-memory mutations,
not arbitrary side effects in handlers. The unit of work, event dispatcher,
handler factory and handlers run in the same dependency-injection scope.
`Commit` must be awaited before that scope ends. Integrations that must continue
after the operation or request are not fire-and-forget domain events; they need
an explicit durable mechanism such as an outbox. Treat one unit of work as one
operation and design external effects and failure recovery explicitly.

See [registrations](../../src/State/DependencyInjection/DependencyInjectionExtensions.cs),
[unit of work](../../src/State/UoW/UnitOfWork.cs) and
[handler factory](../../src/State/Events/EventHandlerFactory.cs).

## Audited values

The unit of work updates audit metadata in the value stored in the aggregate
store, but `ApplyTransition` returns the original transition value. Code needing
the stored audited value should not assume the returned value contains those
updates. See [unit of work](../../src/State/UoW/UnitOfWork.cs).

## Web application and examples

The library does not implement web routing, UI, authentication, authorization,
per-user identity, tenancy, deployment, or a complete example application. The
system current-user provider obtains the operating-system user, not the web
request's authenticated identity. These are integration responsibilities, not
features to infer from the domain interfaces. The
[changelog](../../CHANGELOG.md) mentions a TicketApp example, but no such
application is present in the current repository.
