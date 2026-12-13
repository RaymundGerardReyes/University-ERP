# University-ERP Backend - Rules & Guidelines

This document governs all backend development within `University-ERP-Backend`.

---

## 1. Modular Monolith Architecture

The backend is organized into five high-level business domains containing isolated modules:
- `Academic`: `AcademicScheduling`, `Curriculum`, `Enrollment` (active), `Examination` (owns live gradebook submission & `GradesPostedIntegrationEvent`), `LearningManagement`, `Registrar`, `StudentInformation` *(dormant/superseded folders: `Assessments`, `Teaching`)*
- `Administration`: `Finance`, `HumanResources`, `Payroll`, `Facilities`, `Library`, `AssetManagement`, `Inventory`, `MessCanteen`, `Procurement`, `Transport`
- `Governance`: `EventManagement`, `GrievanceManagement`, `Helpdesk`, `QualityAccreditation`, `VisitorManagement`
- `Platform`: `AnalyticsBI`, `Communication`, `CRM`, `DocumentManagement`, `IdentityAccess`, `MultiCampus`, `Notification`
- `StudentLifecycle`: `Admissions`, `Alumni`, `GuidanceCounseling`, `HealthCenter`, `Hostel`, `PlacementCareer`

### Boundary Enforcement Rules
1. Modules communicate asynchronously through Integration Events or synchronously through MediatR contracts defined in `Contracts/`.
2. A module's internal `DbContext`, domain entities, and repositories are internal and must never be exposed to other modules.
3. Database tables for each module should reside in their own schema (e.g., `admissions.*`, `finance.*`).

---

## 2. Domain-Driven Design (DDD) & CQRS

1. **Entities & Aggregates**:
   - Entities must encapsulate their business invariants.
   - Mutations must occur through explicit methods on the Aggregate Root (e.g., `application.Approve(evaluatorId, notes)`).
   - Never expose public parameterless setters.
2. **Commands & Queries**:
   - Commands mutate state and return `Result<T>` (`Result<bool>` for void ops) from `SharedKernel.Domain.Primitives`.
   - Queries perform read-only queries with `AsNoTracking()` and return DTOs. Never mutate the database inside `GET` query handlers.
3. **Domain Events & Integration Events**:
   - Raised inside aggregate methods via `RaiseDomainEvent(...)` (`AggregateRoot<TId>`).
   - Call `SaveChangesAsync()` **before** publishing events via `IPublisher.Publish(...)`.
   - Note: `SharedKernel.Infrastructure` provides `DomainEventDispatcherInterceptor` / `OutboxMessage`, but most existing modules still publish integration events in-process via MediatR after `SaveChangesAsync()`.

---

## 3. Testing Standards

1. **Unit Tests**:
   - Located in `<Module>.Tests/Unit/`.
   - Test domain aggregates in isolation without database dependencies.
2. **Integration Tests**:
   - Located in `<Module>.Tests/Integration/`.
   - Utilize WebApplicationFactory and test containers or isolated test databases.

