---
trigger: always_on
description: >-
  Rules for Git conventional commits, module-isolated release tagging, and semantic versioning via .scripts/isolated_tag_range.py and isolated_release.sh.
---

# Git, Conventional Commits & Isolated Release Rules

This document specifies the versioning, commit message structure, and release tagging rules for the University-ERP monorepo.

---

## 1. Conventional Commits Format

Every commit message must follow this exact format:

```text
<type>(<scope>): <short description in present tense>

[optional detailed body explaining why this change was made]

[optional footer: e.g. Closes #123, BREAKING CHANGE: ...]
```

### Commit Types
- `feat`: Net-new capability, endpoint, feature slice, or domain rule.
- `fix`: Bug fix, defective query resolution, or regression patch.
- `test`: Adding or refactoring automated tests without changing production logic.
- `refactor`: Code restructuring that neither fixes a bug nor adds a feature.
- `chore`: Dependency updates, tooling, build scripts, or repo maintenance.
- `docs`: Documentation, architecture decision records (ADRs), or runbooks.
- `perf`: Performance optimization, query indexing, or bundle-size reduction.
- `ci`: Changes to CI/CD pipelines, Dockerfiles, or GitHub Actions.

---

## 2. Canonical Scopes Inventory

Use exact scopes corresponding to the monorepo architecture:

### Backend Domain Scopes
- `academic`: Changes across AcademicScheduling, Assessments, Curriculum, Enrollment, Examination, LearningManagement, Registrar, StudentInformation, Teaching.
- `administration`: Changes across AssetManagement, Facilities, Finance, HumanResources, Inventory, Library, MessCanteen, Payroll, Procurement, Transport.
- `governance`: Changes across EventManagement, GrievanceManagement, Helpdesk, QualityAccreditation, VisitorManagement.
- `platform`: Changes across AnalyticsBI, Communication, CRM, DocumentManagement, IdentityAccess, MultiCampus, Notification.
- `student-lifecycle`: Changes across Admissions, Alumni, GuidanceCounseling, HealthCenter, Hostel, PlacementCareer.
- `shared-kernel`: Changes to primitives in `SharedKernel`.
- `contracts`: Changes to cross-module interfaces or integration events in `UniversityErp.Contracts`.

### Frontend Portal Scopes
- `admin-portal`, `admissions-portal`, `applicant-portal`, `faculty-portal`, `finance-console`, `governance-console`, `identity-portal`, `library-portal`, `lms-web`, `payment-gateway`, `platform-console`, `registrar-portal`, `security-portal`, `student-portal`.
- `lms-offline`: Avalonia desktop client.
- `frontend`: Cross-cutting changes affecting multiple portals.
- `frontend-tests`: Changes exclusively in `University-ERP-Frontend/tests/`.

### Shared Library Scopes
- `api-clients`, `auth-sdk`, `core-logger`, `domain-viewmodels`, `offline-sync`, `shell-kit`, `ui-kit`, `vite-config`, `workflow-sdk`.

### Infrastructure & Ops Scopes
- `docker`: `docker-compose.yml` or container configurations.
- `nginx`: Reverse proxy site configurations and SSL snippets.
- `cloudflare`: Zero Trust tunnel configs, Terraform DNS, or WAF rules.
- `observability`: Loki, Alloy, Grafana dashboard definitions, or alert rules.

---

## 3. Isolated Semantic Versioning Engine

Releases are managed by `.scripts/isolated_tag_range.py` (range-based SemVer tagging) and `isolated_release.sh`:
- Each backend cluster/layer, frontend portal, shared library, and ops domain has an **independent release line**.
- Tag format: `<tag-prefix>-v<Major>.<Minor>.<Patch>` using the exact `SCOPE_MAP` prefixes in `.scripts/isolated_tag_range.py`:
  - **Backend**: `backend-academic`, `backend-administration`, `backend-governance`, `backend-platform`, `backend-studentlifecycle`, `backend-bootstrap`, `backend-contracts`, `backend-sharedkernel` (e.g., `backend-administration-v0.9.0`, `backend-bootstrap-v0.8.0`).
  - **Frontend Portals**: `admin-portal`, `admissions-portal`, `applicant-portal`, `faculty-portal`, `finance-console`, `governance-console`, `identity-portal`, `library-portal`, `lms-web`, `payment-gateway`, `platform-console`, `registrar-portal`, `security-portal`, `student-portal` (e.g., `finance-console-v0.14.0`).
  - **Shared Libraries**: `api-clients`, `auth-sdk`, `domain-viewmodels`, `offline-sync`, `shell-kit`, `ui-kit`.
  - **Ops**: `ops-agents` (`.agents/`), `ops-docker` (`docker-compose.yml`).
  - Test directories (`University-ERP-Backend/tests/`, `University-ERP-Frontend/tests/`) and root docs are non-releasing paths and do not mint tags.
- **Bump Ranks (`commit_bump_rank`)**:
  - `BREAKING CHANGE:` in body/footer or `!:` in header → **MAJOR** (`rank 3`).
  - `feat` → **MINOR** (`rank 2`).
  - `fix`, `perf`, `refactor`, `build` → **PATCH** (`rank 1`).
  - `docs`, `test`, `chore`, `ci` → **Skip** (`rank 0`; e.g., `docs(agents): ...` does not bump `ops-agents`).
- **`main` Branch Guard & Standard Release Flow**:
  - `python3 .scripts/isolated_tag_range.py --apply <base>..HEAD HEAD` requires `HEAD` to be on branch `main`.
  - Wrap commit/tag runs with `source .scripts/erp-flow.sh` (`run_and_copy`), sync the working feature pointer (`git branch -f feat/post-73dbb14-completion main`), dry-run `python3 .scripts/isolated_tag_range.py <base>..HEAD HEAD`, then run `--apply`.
  - Push only branches and newly minted tags (`git push origin main <feature-branch> <new-tags>`), plus any unpushed local tags on ancestor commits if `main` was already ahead of `origin/main`.
