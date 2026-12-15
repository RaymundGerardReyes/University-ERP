namespace UniversityErp.Api.Middleware;

using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Authorization;

public class ModuleAuthorizationConvention : IControllerModelConvention
{
    public void Apply(ControllerModel controller)
    {
        var ns = controller.ControllerType.Namespace ?? string.Empty;
        var name = controller.ControllerType.Name;

        // 1. Finance & Payment Portal
        if (MatchesModule(ns, "Finance"))
        {
            if (name == "StatementsEndpoint")
            {
                ApplyReadWritePolicies(controller, "Portal.Payment.Access", "Portal.Finance.Access");
                return;
            }

            if (name == "PaymentSessionEndpoint" ||
                name == "EnrollmentFinanceEndpoint" ||
                name == "CashTransactionsEndpoint" ||
                name == "StudentFinancialsEndpoint")
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.Payment.Access"));
            }
            else
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.Finance.Access"));
            }
            return;
        }

        // 2. Admissions Portal
        if (MatchesModule(ns, "Admissions"))
        {
            if (name == "ApplicationsEndpoint" ||
                name == "ProgramsEndpoint" ||
                name == "EligibilityEndpoint" ||
                name == "GetApplicationStatusEndpoint" ||
                name == "DocumentsEndpoint")
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.ApplicantOrStaff.Access"));
            }
            else
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.Admission.Access"));
            }
            return;
        }

        // 3. Curriculum Portal
        if (MatchesModule(ns, "Curriculum"))
        {
            ApplyReadWritePolicies(controller, "Portal.Curriculum.Read", "Portal.Registrar.Access");
            return;
        }

        // 4. Registrar Portal
        if (MatchesModule(ns, "Registrar") || name.StartsWith("Registrar", StringComparison.Ordinal))
        {
            var policy = name == "ScheduleEndpoint" ? "Portal.FacultyOrRegistrar.Access" : "Portal.Registrar.Access";
            controller.Filters.Add(new AuthorizeFilter(policy));
            return;
        }

        // 5. StudentInformation & Enrollment
        if (MatchesModule(ns, "StudentInformation") || MatchesModule(ns, "Enrollment"))
        {
            if (name == "AdvisingEndpoint" || name == "FacultyStudentsEndpoint")
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.Faculty.Access"));
            }
            else if (name == "StudentsController")
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.Registrar.Access"));
            }
            else if (name == "GetStudentInformationEndpoints")
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.StudentRead.Access"));
            }
            else
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.Student.Access"));
            }
            return;
        }

        // 6. Academic Operations Portal
        if (MatchesModule(ns, "AcademicScheduling") ||
            MatchesModule(ns, "Assessments") ||
            MatchesModule(ns, "Examination") ||
            MatchesModule(ns, "LearningManagement") ||
            MatchesModule(ns, "Teaching") ||
            MatchesModule(ns, "Academic") ||
            ns.Contains(".Faculty", StringComparison.Ordinal))
        {
            if (name == "GetStudentTimetableEndpoint" ||
                name == "DownloadModulePackageEndpoint" ||
                name == "DownloadGradesPackageEndpoint" ||
                name == "SyncOfflineAssignmentsEndpoint" ||
                name == "SyncOfflineAssessmentsEndpoint")
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.StudentRead.Access"));
            }
            else if (name == "LmsEndpoint")
            {
                ApplyReadWritePolicies(controller, "Portal.StudentRead.Access", "Portal.Faculty.Access");
            }
            else
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.Faculty.Access"));
            }
            return;
        }

        // 7. Payroll
        if (MatchesModule(ns, "Payroll"))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.Finance.Access"));
            return;
        }

        // 8. Library (Students/Faculty/Librarians can read & checkout/return; catalog admin mutations stay Librarian/Admin)
        if (MatchesModule(ns, "Library"))
        {
            ApplyLibraryPolicies(controller);
            return;
        }

        // 9. Administration Operations Portal
        if (MatchesModule(ns, "AssetManagement") ||
            MatchesModule(ns, "Facilities") ||
            MatchesModule(ns, "HumanResources") ||
            MatchesModule(ns, "Inventory") ||
            MatchesModule(ns, "MessCanteen") ||
            MatchesModule(ns, "Procurement") ||
            MatchesModule(ns, "Transport") ||
            MatchesModule(ns, "Administration"))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.Admin.Access"));
            return;
        }

        // 10. StudentLifecycle (non-Admissions)
        if (MatchesModule(ns, "Alumni") ||
            MatchesModule(ns, "GuidanceCounseling") ||
            MatchesModule(ns, "HealthCenter") ||
            MatchesModule(ns, "Hostel") ||
            MatchesModule(ns, "PlacementCareer") ||
            MatchesModule(ns, "StudentLifecycle"))
        {
            ApplyReadWritePolicies(controller, "Portal.StudentLifecycle.Access", "Portal.Admin.Access");
            return;
        }

        // 11. Governance & Security Operations
        if (MatchesModule(ns, "VisitorManagement") || MatchesModule(ns, "Helpdesk"))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.GovernanceOrSecurity.Access"));
            return;
        }

        if (MatchesModule(ns, "EventManagement") ||
            MatchesModule(ns, "GrievanceManagement") ||
            MatchesModule(ns, "QualityAccreditation") ||
            MatchesModule(ns, "Governance"))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.Governance.Access"));
            return;
        }

        // 12. Platform Cluster
        if (MatchesModule(ns, "IdentityAccess"))
        {
            if (name == "FacultySettingsEndpoint")
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.Faculty.Access"));
            }
            else if (name == "SecurityAdministrationEndpoint")
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.Admin.Access"));
            }
            else
            {
                controller.Filters.Add(new AuthorizeFilter("Portal.Identity.Access"));
            }
            return;
        }

        if (MatchesModule(ns, "Communication"))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.Identity.Access"));
            return;
        }

        if (MatchesModule(ns, "DocumentManagement"))
        {
            var policy = name == "AcademicDocumentsEndpoint"
                ? "Portal.Faculty.Access"
                : "Portal.ApplicantOrStaff.Access";
            controller.Filters.Add(new AuthorizeFilter(policy));
            return;
        }

        if (MatchesModule(ns, "AnalyticsBI"))
        {
            var policy = name == "AcademicAnalyticsEndpoint"
                ? "Portal.Faculty.Access"
                : "Portal.Platform.Access";
            controller.Filters.Add(new AuthorizeFilter(policy));
            return;
        }

        if (MatchesModule(ns, "CRM") ||
            MatchesModule(ns, "MultiCampus") ||
            MatchesModule(ns, "Notification") ||
            MatchesModule(ns, "Platform"))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.Platform.Access"));
        }
    }

    private static void ApplyLibraryPolicies(ControllerModel controller)
    {
        if (controller.Actions.Count == 0)
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.LibraryAdmin.Access"));
            return;
        }

        foreach (var action in controller.Actions)
        {
            var isRead = action.Attributes.OfType<HttpGetAttribute>().Any();
            var isCirculation = action.ActionName.Contains("Checkout", StringComparison.OrdinalIgnoreCase)
                || action.ActionName.Contains("Return", StringComparison.OrdinalIgnoreCase);

            action.Filters.Add(new AuthorizeFilter(
                (isRead || isCirculation) ? "Portal.Library.Access" : "Portal.LibraryAdmin.Access"));
        }
    }

    private static void ApplyReadWritePolicies(ControllerModel controller, string readPolicy, string writePolicy)
    {
        if (controller.Actions.Count == 0)
        {
            controller.Filters.Add(new AuthorizeFilter(writePolicy));
            return;
        }

        foreach (var action in controller.Actions)
        {
            var isRead = action.Attributes.OfType<HttpGetAttribute>().Any();
            action.Filters.Add(new AuthorizeFilter(isRead ? readPolicy : writePolicy));
        }
    }

    private static bool MatchesModule(string ns, string module) =>
        ns.Equals(module, StringComparison.Ordinal) ||
        ns.StartsWith(module + ".", StringComparison.Ordinal) ||
        ns.Contains("." + module + ".", StringComparison.Ordinal) ||
        ns.EndsWith("." + module, StringComparison.Ordinal);
}
