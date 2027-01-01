# Developer use cases

The primary actor is an application developer; an end user triggers the resulting
application behavior. Examples describe integration choices, not a complete,
copy-and-run web application. In particular, see
[unfinished work](unfinished.md) before integrating the default state and JSON
storage components.

## UC-01: Configure application services

**Goal:** Assemble the services needed by a vertical slice.

**Preconditions:** The application references the relevant AppLibrary projects or
packages and uses Microsoft dependency injection.

**Main flow:**

1. Register `AddSystemServices()` for the default clock and current-user
   providers, or provide application-specific implementations. The default user
   provider represents the system environment, not an authenticated web user.
2. Register `AddStateManagement()` for the in-memory aggregate and mutation
   stores, state manager, unit of work, and event-dispatch infrastructure.
3. Register `AddRepository<TAggregate, TId>()` for each aggregate that a slice
   needs to query. A custom repository can also be registered through the
   provided overload.
4. Provide an `ISnapshotStore` for the state manager. Configure snapshot
   definitions, migrations and a storage implementation if persistence is needed.
   A store read must assemble all aggregate types and replace the in-memory store
   with one `IAggregateStore.SetAll` call.
5. Register each `IDomainEventHandler<TEvent>` that should handle events. Supply
   logging and any dependencies required by application services.

**Outcome:** A request or application operation can resolve its repositories and
unit of work. `AddJsonZipPersistence()` registers JSON readers, writers and the
snapshot registry, but does **not** register an `ISnapshotStore` or state
management. The supplied JSON ZIP store is internal, so additional integration
work is required; see [unfinished work](unfinished.md#json-zip-store-integration).

**Other options:** Core also supplies nested options registration and validation
helpers, and helpers for registering interface implementations. The application
remains responsible for configuring and validating its own settings.

**Source:** [system services](../../src/Core/DependencyInjection/AddSystemServiceExtensions.cs),
[state registrations](../../src/State/DependencyInjection/DependencyInjectionExtensions.cs),
[JSON registrations](../../src/Persistence.Json/DependencyInjectionExtensions.cs),
[nested options](../../src/Core/Options/OptionsBuilderExtensions.cs).

## UC-02: Define and change an aggregate

**Goal:** Express a business change without mutating an existing aggregate.

**Preconditions:** The developer defines an aggregate and its identifier using
`IAggregate<TId>` and `IEntityId`, and implements its business rules.

**Main flow:**

1. The application obtains or constructs an aggregate.
2. Domain logic validates the requested change and creates a new aggregate value.
3. The domain returns a `Transition<TAggregate>` marked created, modified,
   deleted, or reordered. A transition may carry domain events.
4. The application handles validation failures instead of applying an invalid
   transition, then passes a successful transition to a unit of work.

**Outcome:** Domain logic describes the change; the unit of work applies it. A
transition alone does not save anything.

**Audit and deletion:** An aggregate implementing `IAuditable<TAggregate>` can
receive creation or modification metadata from the unit of work. A deleted
aggregate implementing `ISoftDeletable<TAggregate>` is retained with delete
metadata; otherwise it is removed from the aggregate store. Default repository
queries do not filter soft-deleted aggregates, so the application must decide
how to expose them.

**Source:** [aggregate contract](../../src/Entities/Entities/IAggregate.cs),
[transition](../../src/Entities/Transitions/Transition.cs),
[transition helpers](../../src/Entities/Transitions/DomainTransitionExtensions.cs),
[unit of work](../../src/State/UoW/UnitOfWork.cs).

## UC-03: Maintain an ordered collection

**Goal:** Add, replace, remove, or reorder child entities while preserving the
immutable aggregate boundary.

**Preconditions:** The aggregate owns an `ImmutableOrderedCollection<TEntity,
TId>` and exposes an `AggregateOrderedCollection` proxy with an update function
that returns the updated aggregate or an invariant failure.

**Main flow:**

1. The application obtains the proxy from the current aggregate.
2. It calls an operation such as `Add`, `Replace`, `Remove`, `Clear`,
   `MoveUp`, or `MoveToPosition`.
3. On success, it applies the returned transition through the unit of work and
   uses the new aggregate for subsequent operations.

**Alternatives:** Invalid operations and unchanged moves return failures. Changes
to membership produce modified transitions; moves produce reordered transitions.
The proxy is bound to the aggregate value from which it was obtained; do not
reuse it after the aggregate changes. The operations do not automatically add
domain events.

**Source and example:** [ordered collection proxy](../../src/Entities/Entities/AggregateOrderedCollection.cs)
and [repository README](../../README.md#ordered-entities-in-an-immutable-aggregate).

## UC-04: Query aggregates

**Goal:** Populate a screen or handle a request using current aggregate state.

**Preconditions:** State has been initialized as appropriate for the application,
and the aggregate's repository is registered.

**Main flow:** Resolve `IRepository<TAggregate, TId>`, call `Get(id)` for one
aggregate or `GetAll()` for all aggregates, and map the result to the
application's response or view model.

**Alternatives:** `Get` returns an entity-not-found failure if the identifier is
absent; `GetAll` returns an empty sequence when no instances exist. For
application-specific queries or soft-delete filtering, provide a custom
repository or filter explicitly.

**Source:** [repository contract](../../src/Entities/Repositories/IRepository.cs),
[default repository](../../src/State/Repositories/Repository.cs).

## UC-05: Commit a unit of work

**Goal:** Apply one user operation, including its domain events, as a named
in-memory mutation batch.

**Preconditions:** The operation has a scoped `IUnitOfWork`, a successful
transition, and any required event handlers.

```mermaid
sequenceDiagram
    actor User
    participant App as Web application
    participant Domain as Aggregate
    participant UoW as Unit of work
    participant Store as In-memory aggregate store
    participant Events as Event handlers
    participant History as Mutation history
    User->>App: Request a change
    App->>Domain: Validate and create transition
    Domain-->>App: Transition or failure
    App->>UoW: ApplyTransition(transition)
    UoW->>Store: Apply aggregate change
    App->>UoW: Commit(description)
    UoW->>Events: Dispatch queued events sequentially
    alt Handler failure or exception
        UoW->>Store: Revert recorded mutations
        UoW-->>App: Failure
    else Success
        UoW->>History: Register mutation batch
        UoW-->>App: Success
    end
```

**Main flow:**

1. Apply each successful transition with `ApplyTransition`.
2. Call `Commit(description)`. The unit of work dispatches queued events and,
   when mutations exist, registers one batch for undo and redo. Await `Commit`
   before ending the dependency-injection scope used for the operation.
3. Report the result to the user. Call the state manager's `Save` separately
   when durable persistence is required.

**Alternatives and boundaries:** Changes are applied to the in-memory store
before `Commit`, not isolated until commit. On an event failure or exception
during commit, the unit of work rolls back its recorded mutations. The
application can also call `Rollback` explicitly. Rollback does not guarantee
reversal of external effects already performed by event handlers. Domain event
handlers share the operation's scope and are awaited sequentially. Fire-and-forget
integration after the request is not supported by this dispatch mechanism and
should be implemented separately, for example through an outbox. A handler
failure is returned to the caller. See the [limitations](unfinished.md#unit-of-work-and-event-handlers)
before using this as a web transaction boundary.

**Source:** [unit of work contract](../../src/State/UoW/IUnitOfWork.cs),
[implementation](../../src/State/UoW/UnitOfWork.cs),
[event dispatcher](../../src/State/Events/EventDispatcher.cs).

## UC-06: Navigate change history

**Goal:** Let an end user undo or redo a committed operation.

**Preconditions:** State management is configured and the operation committed a
mutation batch.

**Main flow:**

1. Read `IMutationStore.CanUndo`, `CanRedo`, and the optional descriptions to
   enable and label UI actions.
2. Call `Undo()` or `Redo()` and handle the returned result.
3. Refresh the displayed data from the repository.

**Alternatives:** Calling an unavailable action returns a failure. A new
committed mutation clears redo history. A successful load or save clears both
history stacks; undo and redo are in-memory operations and do not themselves
save to disk. `IApplicationStateManager.GetStatus()` exposes initialization,
modification and history flags.

**Source:** [mutation store](../../src/State/Mutations/InMemoryMutationStore.cs),
[state manager](../../src/State/State/ApplicationStateManager.cs).

## UC-07: Persist and restore snapshots

**Goal:** Save aggregate state and later restore a selected or latest saved state.

**Preconditions:** A working `ISnapshotStore` is registered. For the supplied
JSON ZIP building blocks, a developer must first address the
[integration gap](unfinished.md#json-zip-store-integration), provide
`IApplicationConfiguration`, and register an `ISnapshotMapper` and snapshot
definition for each aggregate with `AddSnapshot`.

```mermaid
flowchart TD
    Save[Save requested] --> Map[Map registered aggregates to snapshots]
    Map --> Write[Write versioned snapshot documents]
    Write --> Saved[On success: clear mutation history]
    Load[Load latest or selected identifier] --> Read[Read snapshot documents]
    Read --> Migrate[Migrate older versions as needed]
    Migrate --> Restore[Map snapshots back to aggregates]
    Restore --> Loaded[On success: initialize and clear history]
```

**Main flow:**

1. Define serializable snapshot types with a positive `SchemaVersion`, and
   implement `ISnapshotMapper<TDomainObject, TSnapshot>` in both directions.
2. Register aggregate snapshots using `AddSnapshot<TAggregate, TSnapshot,
   TMapper>(resourceName)`. Register reusable non-aggregate mappers separately.
3. At an application-defined point, call `IApplicationStateManager.Load()` for
   the latest state, or `Load(identifier)` for a selected state. An
   `ISnapshotStore` exposes available identifiers.
4. After changes, call `Save()` and handle its result. A successful save clears
   mutation history.

**JSON ZIP behavior:** The writer creates a timestamp-named ZIP in the configured
data directory, with a JSON entry per resource containing a schema version and
items. The reader matches resources and versions against the registry. A missing
or unknown resource/version can produce a failure. Loading without an identifier
selects the lexicographically latest ZIP name; if there is no directory or ZIP,
the supplied store does not provide an empty-state initialization path.

**Limitations:** Loading multiple aggregate types has a data-loss issue described
in [unfinished work](unfinished.md#loading-multiple-aggregate-types). Save and
load behavior, including errors and concurrent access, must be addressed before
relying on this for a web application.

**Source:** [snapshot registration](../../src/Persistence/DependencyInjection/DependencyInjectionExtensions.cs),
[snapshot mapper](../../src/Persistence/Snapshots/ISnapshotMapper.cs),
[JSON store](../../src/Persistence.Json/Persistence/JsonZipSnapshotStore.cs),
[writer](../../src/Persistence.Json/Persistence/JsonZipSnapshotWriter.cs).

## UC-08: Migrate snapshot versions

**Goal:** Read previously saved data after the snapshot schema evolves.

**Preconditions:** An older snapshot type and a current type implement `ISnapshot`
and have distinct positive schema versions.

**Main flow:**

1. Implement `ISnapshotMigration<TOldSnapshot, TNewSnapshot>` for each step.
2. Register each step with `AddSnapshotMigration` and register the current
   snapshot definition.
3. On load, the reader identifies the saved resource and version. The snapshot
   store follows the registered migration chain until the current snapshot type,
   then maps it back to the aggregate.

**Alternatives:** Registry validation rejects duplicate definitions, invalid
versions, and invalid or disconnected chains. A snapshot with no usable
migration returns a failure. Migrations should be sequential; retain old snapshot
types and migration steps while supporting old files.

**Source:** [migration contract](../../src/Persistence/Snapshots/ISnapshotMigration.cs),
[registry builder](../../src/Persistence/DependencyInjection/SnapshotRegistryBuilder.cs),
[JSON snapshot store](../../src/Persistence.Json/Persistence/JsonZipSnapshotStore.cs).

## UC-09: Generate letters, invoices, labels and lists

**Goal:** Generate PDF files for printed correspondence, invoices, labels or lists
without coupling the consuming application to QuestPDF.

**Current behavior:** The application depends on `IDocumentGenerator`. Its
`PrintLabels`, `PrintLetter` and `PrintInvoice` methods accept public request
DTOs and asynchronously write PDF files. Each operation receives the complete
output path and returns a `Result<FileInfo>`. `PrintLetter` combines reusable
`LetterContent` with one `ReceiverData`; `PrintLetters` reuses the same content
with a list of receivers. Invoice methods use `InvoiceContent` with one
`InvoiceReceiverData` or a list. Each batch creates one combined PDF.
QuestPDF-specific interfaces and compositors remain internal.

`PrintList<T>` accepts a `ListDocumentData<T>` containing a title, typed items,
and fixed-width `ListColumn<T>` definitions. Each column supplies its title,
width in millimetres, and `Func<T, string>` value selector. The selector owns
all value formatting. The first page shows the title and generation date
inline. The column header repeats on following pages, while the document title
does not. Cell text wraps and rows remain together when possible. The footer
shows the generation date at the left and `Pagina {current} van {total}` at the
right. An empty item list still produces a valid document with the title and
column header.

Invalid request or configuration input is returned as an `ExceptionFailure`.
Rendering and file-system failures are returned as a `SystemFailure`.
Cancellation remains an `OperationCanceledException` so callers can stop an
operation using the supplied cancellation token. Document sizes are validated
as positive values, margins may not be negative or consume the complete page,
and font sizes must be positive. Label rows and columns must also be positive.
List column widths must be positive, at least one column is required, and their
combined width must fit inside the configured page width minus margins.

Shared correspondence information is stored in `CorrespondenceData`.
`LetterContent` combines it with reusable body text and configuration.
`InvoiceContent` stores the text before and after the invoice table plus the
total description and configuration. The generic salutation belongs to
`CorrespondenceData`, while the receiver-specific address and greeting belong to
`ReceiverData`. `InvoiceReceiverData` adds the receiver's invoice lines.
Consequently, batch generation does not duplicate the sender, dates, salutation,
content or layout.

`AddQuestPdfPrinting` registers the internal QuestPDF implementation with the
dependency injection container. The application selects the applicable QuestPDF
license through the library-defined
`QuestPdfLicense` value, so no QuestPDF type is needed in the public contract;
it remains responsible for selecting a license under which it may use QuestPDF.
Further delivery of the created file is host-specific.
The list generation date is obtained once per document from `IDateTimeProvider`;
`AddQuestPdfPrinting` registers the existing system provider unless the
application supplied an alternative.

```csharp
services.AddQuestPdfPrinting(QuestPdfLicense.Community);

IDocumentGenerator documents = serviceProvider.GetRequiredService<IDocumentGenerator>();
var correspondence = new CorrespondenceData(
    "Welcome",
    "Amsterdam",
    new DateOnly(2026, 12, 27),
    "Kind regards,",
    sender);

Result<FileInfo> letter = await documents.PrintLetter(
    Letter.Content(
        correspondence,
        ["First paragraph.", "Second paragraph."]),
    Letter.Receiver(addressee, "Dear reader,"),
    "/downloads/letter.pdf");

Result<FileInfo> letters = await documents.PrintLetters(
    letterContent,
    [firstReceiver, secondReceiver],
    "/downloads/letters.pdf");

Result<FileInfo> invoice = await documents.PrintInvoice(
    Invoice.Content(
        correspondence,
        ["Invoice details:"],
        ["Please pay within 30 days."]),
    Invoice.Receiver(
        addressee,
        "Dear reader,",
        [Invoice.Line("Consulting", 125m)]),
    "/downloads/invoice.pdf");

Result<FileInfo> list = await documents.PrintList(
    ListFactory.Create(
        "Customers",
        customers,
        [
            ListFactory.Column<Customer>(
                "Name",
                45,
                customer => customer.Name),
            ListFactory.Column<Customer>(
                "City",
                35,
                customer => customer.City)
        ]),
    "/downloads/customers.pdf");
```

**Source:** [public generator interface](../../src/Documents/Documents/IDocumentGenerator.cs),
[QuestPDF implementation](../../src/Documents/Documents/QuestPdfDocumentGenerator.cs),
[letter DTOs](../../src/Documents/Letters/LetterContent.cs),
[invoice DTOs](../../src/Documents/Invoices/InvoiceContent.cs),
[label DTO](../../src/Documents/Labels/LabelDocumentData.cs),
[list DTOs](../../src/Documents/Lists/ListDocumentData.cs).
