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

        // 1. Finance & Payment Portal (action-aware on StatementsEndpoint so students/applicants can read without posting adjustments)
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

        // 2. Admissions Portal (Applicant-facing endpoints allow Applicant + staff; workflow/committee endpoints stay staff-only)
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

        // 3. Curriculum Portal (GET catalog/programs readable by all portal roles; POST mutations locked to Registrar/Admin)
        if (MatchesModule(ns, "Curriculum"))
        {
            ApplyReadWritePolicies(controller, "Portal.Curriculum.Read", "Portal.Registrar.Access");
            return;
        }

        // 4. Registrar Portal (ScheduleEndpoint shared with Faculty; remaining Registrar endpoints locked to Registrar/Admin)
        if (MatchesModule(ns, "Registrar") || name.StartsWith("Registrar", StringComparison.Ordinal))
        {
            var policy = name == "ScheduleEndpoint" ? "Portal.FacultyOrRegistrar.Access" : "Portal.Registrar.Access";
            controller.Filters.Add(new AuthorizeFilter(policy));
            return;
        }

        // 5. StudentInformation & Enrollment (Faculty advising/student-list endpoints map to Faculty; enrollment writes to Registrar; reads to StudentRead)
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

        // 6. Academic Operations Portal (Student-consumed timetable/offline endpoints allow StudentRead; remaining map to Faculty)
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

        // 7. Payroll (Finance Console + Admin)
        if (MatchesModule(ns, "Payroll"))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.Finance.Access"));
            return;
        }

        // 8. Administration Operations Portal
        if (MatchesModule(ns, "AssetManagement") ||
            MatchesModule(ns, "Facilities") ||
            MatchesModule(ns, "HumanResources") ||
            MatchesModule(ns, "Inventory") ||
            MatchesModule(ns, "Library") ||
            MatchesModule(ns, "MessCanteen") ||
            MatchesModule(ns, "Procurement") ||
            MatchesModule(ns, "Transport") ||
            MatchesModule(ns, "Administration"))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.Admin.Access"));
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
