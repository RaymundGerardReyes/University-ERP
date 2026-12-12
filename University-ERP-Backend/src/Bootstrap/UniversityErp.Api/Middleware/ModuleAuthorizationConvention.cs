namespace UniversityErp.Api.Middleware;

using System;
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
            if (name == "PaymentSessionEndpoint" || name == "EnrollmentFinanceEndpoint")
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
            controller.Filters.Add(new AuthorizeFilter("Portal.Admission.Access"));
            return;
        }

        // 3. Registrar Portal (checked before Academic.* so Academic.Presentation.Endpoints.RegistrarController maps here)
        if (MatchesModule(ns, "Registrar") || name.StartsWith("Registrar", StringComparison.Ordinal))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.Registrar.Access"));
            return;
        }

        // 4. Student Portal
        if (MatchesModule(ns, "StudentInformation") || MatchesModule(ns, "Enrollment"))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.Student.Access"));
            return;
        }

        // 5. Faculty / Academic Operations Portal
        if (MatchesModule(ns, "AcademicScheduling") ||
            MatchesModule(ns, "Assessments") ||
            MatchesModule(ns, "Curriculum") ||
            MatchesModule(ns, "Examination") ||
            MatchesModule(ns, "LearningManagement") ||
            MatchesModule(ns, "Teaching") ||
            MatchesModule(ns, "Academic") ||
            ns.Contains(".Faculty", StringComparison.Ordinal))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.Faculty.Access"));
            return;
        }

        // 6. Administration Operations Portal
        if (MatchesModule(ns, "AssetManagement") ||
            MatchesModule(ns, "Facilities") ||
            MatchesModule(ns, "HumanResources") ||
            MatchesModule(ns, "Inventory") ||
            MatchesModule(ns, "Library") ||
            MatchesModule(ns, "MessCanteen") ||
            MatchesModule(ns, "Payroll") ||
            MatchesModule(ns, "Procurement") ||
            MatchesModule(ns, "Transport") ||
            MatchesModule(ns, "Administration"))
        {
            controller.Filters.Add(new AuthorizeFilter("Portal.Admin.Access"));
        }

        // IdentityAccess, Governance, Platform, and other StudentLifecycle endpoints fall back
        // to the global RequireAuthenticatedUser FallbackPolicy (while [AllowAnonymous] actions remain public).
    }

    private static bool MatchesModule(string ns, string module) =>
        ns.Equals(module, StringComparison.Ordinal) ||
        ns.StartsWith(module + ".", StringComparison.Ordinal) ||
        ns.Contains("." + module + ".", StringComparison.Ordinal) ||
        ns.EndsWith("." + module, StringComparison.Ordinal);
}
