# Functional documentation

This documentation is for a developer using AppLibrary to build a web application
around an immutable domain and vertical slices. It describes the behavior visible in
the current source, not a promise that every integration is ready for production.

## Start here

1. Read the [use cases](use-cases.md) to choose the building blocks for an
   application.
2. Read [unfinished work and limitations](unfinished.md) before relying on
   persistence, shared state, or document generation.
3. Use the linked source files for exact API signatures and implementation details.

The repository targets .NET 11 and enables preview language features; see
[`Directory.Build.props`](../../Directory.Build.props). The current repository does
not include a working example web application.

## Roles and responsibilities

The **application developer** models the domain, implements application-specific
rules, composes services, and decides when to load and save. An **end user**
interacts with the resulting application. AppLibrary supplies domain, state,
persistence, and document-related building blocks; it does not supply a complete
web application, its UI, HTTP endpoints, authentication, authorization, or
deployment.

```mermaid
flowchart LR
    User[End user] --> Web[Developer-built web application]
    Developer[Application developer] --> Web
    Web --> Core[Core: services and options]
    Web --> Domain[Entities: domain and transitions]
    Web --> State[State: repositories and unit of work]
    Domain --> State
    State --> Store[Snapshot store abstraction]
    Store -. integration incomplete .-> Json[JSON ZIP implementation]
    Web --> Docs[Documents: letters, invoices, labels and lists]
```

## Use-case index

| Goal | Use case |
| --- | --- |
| Assemble an application | [UC-01: Configure application services](use-cases.md#uc-01-configure-application-services) |
| Model business behavior | [UC-02: Define and change an aggregate](use-cases.md#uc-02-define-and-change-an-aggregate) |
| Manage ordered child entities | [UC-03: Maintain an ordered collection](use-cases.md#uc-03-maintain-an-ordered-collection) |
| Show domain data | [UC-04: Query aggregates](use-cases.md#uc-04-query-aggregates) |
| Apply changes and events | [UC-05: Commit a unit of work](use-cases.md#uc-05-commit-a-unit-of-work) |
| Undo or redo changes | [UC-06: Navigate change history](use-cases.md#uc-06-navigate-change-history) |
| Save and restore state | [UC-07: Persist and restore snapshots](use-cases.md#uc-07-persist-and-restore-snapshots) |
| Evolve saved data | [UC-08: Migrate snapshot versions](use-cases.md#uc-08-migrate-snapshot-versions) |
| Produce documents | [UC-09: Generate letters, invoices, labels and lists](use-cases.md#uc-09-generate-letters-invoices-labels-and-lists) |
