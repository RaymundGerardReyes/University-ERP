# Backend Module Maturity Baseline (Post-`fdae461` + Step 1)

Check this reference before scaffolding or modifying a module under `University-ERP-Backend/src/Modules/`.

| Cluster | Module | Status | Notes |
| :--- | :--- | :--- | :--- |
| **Academic** | `StudentInformation` | **Live (DB)** | Owns `Student` & `StudentAcademicRecord` (`academic` + `advising` schemas). Real profile/enrollments/GPA/clearance. |
| **Academic** | `Curriculum` | **Live (DB)** | Normalized 5-table `curriculum` schema, `IRegistrarCurriculumApi`, real `BrowseCoursesQuery`. |
| **Academic** | `Examination` | **Live (DB)** | Owns live gradebook submission + `GradesPostedIntegrationEvent`, `ExamResult`, `QuestionItem`, `LogProctoringIncidentEndpoint`. |
| **Academic** | `Registrar` | **Live (DB)** | `registrar` schema DDL, `RegistrarRepository`, transcript/clearance/validation persistence. *(GPA scale alignment still pending.)* |
| **Academic** | `AcademicScheduling` | **Live (DB)** | `academic_scheduling` schema (`CourseSections`, `AttendanceRecords`, `RoomAllocations`, `ClassSessions`), `ParseSchedule()`. |
| **Academic** | `LearningManagement` | **Live (DB)** | Dual DbContext registered (`LearningManagementDbContext`, `LmsDbContext`), composite offline PKs, `ScheduleTokenVerifier`. |
| **Academic** | `Enrollment` | **Live (DB)** | Activated in `a9cd0eb` (`EnrollmentDbContext`, `WaitlistRepository`, `AddCourse`/`DropCourse`/`Waitlist`, Migrator DDL). |
| **Academic** | `Assessments`, `Teaching` | **Dormant** | Superseded by `Examination` and `AcademicScheduling`; 0 production `.csproj` files. Do not scaffold here. |
| **Administration** | `Finance` | **Live (DB)** | `IFinanceBillingApi`, `[REF:]` idempotency, HMAC webhooks, `ReturnUrl` DDL/migration. *(Wave 2: `PayrollCalculated` consumer, `Budgets`/`Scholarships` DB pending.)* |
| **Administration** | `HumanResources` | **Live (DB)** | Wave 1 completed: `hr."Employees"`, `OnboardEmployee` + `GET /api/v1/hr/employees`. |
| **Administration** | `Payroll` | **Live (DB)** | Wave 1 completed: `payroll."Payslips"`, `PayrollCalculatedIntegrationEvent`, live `GET /api/v1/payroll/records` & `/runs`. |
| **Administration** | `Facilities` | **Live (DB)** | Wave 1 completed: `facilities."FacilityReservations"`, overlap conflict check, `IFacilitiesSpaceAvailabilityApi`. |
| **Administration** | `Library` | **Live (DB)** | Wave 1 completed: `library."CatalogItems"`, `GET/POST /catalog`, `checkout` & `return`. |
| **Administration** | `AssetManagement`, `Inventory`, `MessCanteen`, `Procurement`, `Transport` | **Stub (Wave 2)** | Minimal single-aggregate scaffolds with 0 Infrastructure `.cs` files and stub handlers. |
| **StudentLifecycle** | `Admissions` | **Live (DB)** | Sequential workflow endpoints (`/complete-interview`, `/enroll`), sanitized `DocumentsEndpoint`, read-only GET queries. |
