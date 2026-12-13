---
trigger: glob
glob: "University-ERP-Frontend/tests/**"
description: >-
  Rules for authoring, mocking, and executing Vitest and React Testing Library unit tests across all 14 frontend portals and shared libraries.
---

# Canonical Frontend Unit Testing Rules

This document specifies the rules and testing patterns for all unit tests under `University-ERP-Frontend/tests/Unit/`.

---

## 1. Directory Structure & File Placement

- **Canonical Paths**:
  - Unit tests: `University-ERP-Frontend/tests/Unit/<portal-name>/<FeatureName>.unit.test.tsx`
    - Example: `tests/Unit/admissions-portal/AdmissionCases.unit.test.tsx`
    - Example: `tests/Unit/registrar-portal/AddDropOversight.unit.test.tsx`
    - Example: `tests/Unit/libs/ui-kit/Button.unit.test.tsx`
  - Regression tests: `University-ERP-Frontend/tests/Regression/<scope>/<FeatureName>.regression.test.tsx`
    - Example: `tests/Regression/api-clients/ApiClientTransport.regression.test.tsx`
    - Example: `tests/Regression/faculty-portal/Assessments.regression.test.tsx`
- **Never** place test files directly inside `apps/<portal-name>/src/features/`. All tests are centralized under `tests/`.

---

## 2. Test File Setup Standard

Every test file must import test runners from `vitest` and render within both `QueryClientProvider` and `MemoryRouter`:

```tsx
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { describe, expect, it, vi, beforeEach } from 'vitest';
import '@testing-library/jest-dom';

// Import the component under test
import { [FeatureName]Page } from '../../../apps/<portal-name>/src/features/<FeatureName>/[FeatureName].page';
```

---

## 3. Mandatory Mocking Boundaries

Unit tests must execute in complete isolation without real HTTP requests or live identity dependencies.

### Auth SDK Mocking
Always mock `@university-erp/auth-sdk` to simulate an authenticated user with proper role attributes:

```tsx
vi.mock('@university-erp/auth-sdk', () => ({
  useAuth: () => ({
    user: { id: 'usr-test-01', name: 'Test User', role: 'Staff' },
    identity: { id: 'usr-test-01', email: 'test@university.edu' },
    isAuthenticated: true,
    login: vi.fn(),
    logout: vi.fn(),
  }),
  // If the component renders route guards:
  RegistrarGuard: ({ children }: { children: React.ReactNode }) => <>{children}</>,
  FacultyGuard: ({ children }: { children: React.ReactNode }) => <>{children}</>,
  IdentityGuard: ({ children }: { children: React.ReactNode }) => <>{children}</>,
  FinanceGuard: ({ children }: { children: React.ReactNode }) => <>{children}</>,
  LMSGuard: ({ children }: { children: React.ReactNode }) => <>{children}</>,
}));
```

### API Client Mocking
Always mock `@university-erp/api-clients` to prevent network calls and return controlled fixture data:

```tsx
vi.mock('@university-erp/api-clients', () => ({
  apiClient: {
    get: vi.fn().mockResolvedValue({ data: [] }),
    post: vi.fn().mockResolvedValue({ data: {} }),
    put: vi.fn().mockResolvedValue({ data: {} }),
    delete: vi.fn().mockResolvedValue({ data: {} }),
  },
  // If feature calls named domain api objects:
  admissionsApi: {
    getApplications: vi.fn().mockResolvedValue([]),
  },
}));
```

---

## 4. Syntax & String Escaping Safety Rules

### Crucial Apostrophe Rule: ALWAYS Use Double Quotes
When authoring test titles, describe blocks, or `it.todo()` statements containing contractions or possessive nouns (e.g., `applicant's`, `dean's`, `system's`, `doesn't`), **ALWAYS wrap the title in double quotes**:

```ts
// ✅ Correct: Double quotes protect single apostrophes
it.todo("should verify the applicant's submitted documents");
it("displays the student's current gradebook standing", () => { ... });

// ❌ Broken: Unescaped single quotes cause fatal JavaScript parser syntax errors
it.todo('should verify the applicant's submitted documents');
```

---

## 5. Robust DOM Querying Best Practices

1. **Avoid ambiguous text queries**:
   When multiple elements contain identical words (e.g. `<option value="Active">Active</option>` and `<Badge>Active</Badge>`), DO NOT use `screen.getByText('Active')`.
   - Instead, specify selector or role: `screen.getByRole('option', { name: 'Active' })` or `screen.getByTestId('status-badge')`.
2. **Button Assertions**:
   Query buttons by accessible role and exact name:
   `screen.getByRole('button', { name: /accept admission/i })`
3. **Async Elements**:
   Use `await screen.findByRole(...)` or `waitFor()` when asserting on elements rendered after React Query resolves.

---

## 6. Asynchronous Skeleton Handling & Router Scope Invariants

### 1. Skeleton Loaders Preclude Synchronous Assertions
Components utilizing React Query hooks often render skeleton placeholders (`<div className="skeleton" />`) on initial mount.
- ❌ **Anti-Pattern**: Placing synchronous assertions before `waitFor`:
  ```tsx
  renderComponent();
  expect(screen.getByRole('heading', { level: 1 })).toBeInTheDocument(); // FAILS: DOM only contains skeleton
  await waitFor(() => { ... });
  ```
- ✅ **Required Pattern**: Always place assertions on async elements inside `waitFor()`:
  ```tsx
  renderComponent();
  await waitFor(() => {
    expect(screen.getByRole('heading', { level: 1 })).toBeInTheDocument();
  });
  ```

### 2. Ambiguity in Master-Detail & Table Workbenches
Identifiers (e.g. `APP-101`, `TXN-CSH-123`) frequently render in both summary tables and detail inspector panels.
- ❌ **Anti-Pattern**: `screen.getByText('APP-101')` throws `Found multiple elements with the text: APP-101`.
- ✅ **Required Pattern**: Use `expect(screen.getAllByText('APP-101').length).toBeGreaterThan(0)` or scope queries via `within(panel).getByText('APP-101')`.

### 3. Mandatory Router Wrapping for URL Param Hooks
Any component consuming `useSearchParams()` or `useLocation()` will throw `useLocation() may be used only in the context of a <Router> component` if rendered without a router.
- Always wrap test renders in `<MemoryRouter>` even for isolated page tests.

---

## 7. Forbidden False-Confidence Test Patterns

1. **No Inline Fake Components**: Never define a dummy component inside a `.unit.test.tsx` file instead of importing the real page from `apps/<portal-name>/src/features/...`.
2. **No Tautology Padding**: Never write `expect(true).toBe(true)` or negative-existence checks for unbuilt UI (`expect(screen.queryBy...()).toBeNull()`) to inflate passing test counts.
3. **No Cross-Portal Misplaced Tests**: Tests under `tests/Unit/<portal-a>/` must only test components belonging to `<portal-a>`.
4. **No Container-Only or Heading-Only Smoke Tests**: Asserting only `expect(container).toBeDefined()` or `expect(screen.getByRole('heading')).toBeInTheDocument()` does not verify a feature; assert rendered domain data, states, and user interactions.


