namespace UniversityErp.Tests.EndToEnd;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Library.Infrastructure.Persistence;
using Payroll.Infrastructure.Persistence;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using UniversityErp.Api.Middleware;
using Xunit;

public sealed class UniversityErpApiFactory : WebApplicationFactory<Program>
{
    public const string TestJwtSecret = "UniversityErp_E2E_SuperSecret_SigningKey_2026_32BytesMin!";
    public const string TestJwtIssuer = "UniversityErp.Tests.Issuer";
    public const string TestJwtAudience = "UniversityErp.Tests.Audience";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWT_SECRET_KEY"] = TestJwtSecret,
                ["JWT_ISSUER"] = TestJwtIssuer,
                ["JWT_AUDIENCE"] = TestJwtAudience,
                ["PaymentGateway:WebhookSecret"] = "e2e_webhook_secret_key_2026",
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Port=5432;Database=erp_e2e_test;Username=postgres;Password=postgres"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<PayrollDbContext>));
            services.RemoveAll(typeof(DbContextOptions<PayrollDbContext>));
            services.RemoveAll(typeof(PayrollDbContext));
            services.AddDbContext<PayrollDbContext>(options =>
                options.UseInMemoryDatabase("UniversityErp_E2E_Payroll"));

            services.RemoveAll(typeof(IDbContextOptionsConfiguration<LibraryDbContext>));
            services.RemoveAll(typeof(DbContextOptions<LibraryDbContext>));
            services.RemoveAll(typeof(LibraryDbContext));
            services.AddDbContext<LibraryDbContext>(options =>
                options.UseInMemoryDatabase("UniversityErp_E2E_Library"));
        });
    }

    public static string CreateJwt(string role, string? userId = null)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwtSecret));
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = TestJwtIssuer,
            Audience = TestJwtAudience,
            Expires = DateTime.UtcNow.AddMinutes(30),
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId ?? Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Role, role),
                new Claim("role", role)
            }),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}

[Collection(UniversityErpApiCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class ApiHttpPipelineAndRbacEndToEndTests
{
    private readonly HttpClient _client;

    public ApiHttpPipelineAndRbacEndToEndTests(UniversityErpApiFactory factory)
    {
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    [Theory]
    [InlineData("/health/live", "Live")]
    [InlineData("/health/ready", "Ready")]
    public async Task HealthEndpoints_AllowAnonymous_AndReturnExpectedStatusPayload(string route, string expectedStatus)
    {
        var response = await _client.GetAsync(route);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain(expectedStatus);
    }

    [Fact]
    public async Task ClientTelemetryEndpoint_AllowAnonymous_AcceptsStructuredPayload()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/platform/telemetry/client-log",
            new { Level = "INFO", Prefix = "E2E", Message = "Pipeline probe" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("GET", "/api/v1/finance/budgets/summary")]
    [InlineData("GET", "/api/v1/admissions/faculty/pending")]
    [InlineData("POST", "/api/v1/admissions/APP-TEST-1/complete-interview")]
    [InlineData("POST", "/api/v1/admissions/APP-TEST-1/enroll")]
    [InlineData("GET", "/api/v1/academic/registrar/clearances/pending")]
    [InlineData("GET", "/api/v1/students/profile/STU-2026-0001")]
    [InlineData("POST", "/api/v1/hr/employees/onboard")]
    [InlineData("GET", "/api/v1/payroll/runs")]
    public async Task ProtectedEndpoints_WithoutToken_Return401Unauthorized(string method, string route)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), route);
        if (method == "POST")
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [Trait("Category", "Regression")]
    [InlineData("Student", "GET", "/api/v1/finance/budgets/summary")]
    [InlineData("Student", "GET", "/api/v1/admissions/faculty/pending")]
    [InlineData("Applicant", "POST", "/api/v1/admissions/APP-TEST-1/complete-interview")]
    [InlineData("Applicant", "POST", "/api/v1/admissions/APP-TEST-1/enroll")]
    [InlineData("Student", "GET", "/api/v1/academic/registrar/clearances/pending")]
    [InlineData("Faculty", "GET", "/api/v1/academic/registrar/clearances/pending")]
    [InlineData("Applicant", "POST", "/api/v1/hr/employees/onboard")]
    [InlineData("Applicant", "GET", "/api/v1/payroll/runs")]
    [InlineData("Applicant", "GET", "/api/v1/students/profile/STU-2026-0001")]
    public async Task Regression_CrossPortalRoleAccess_Returns403Forbidden(string role, string method, string route)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt(role));
        if (method == "POST")
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden,
            $"role '{role}' must be denied access to '{method} {route}' by ModuleAuthorizationConvention");
    }

    [Theory]
    [Trait("Category", "Regression")]
    [InlineData("Applicant", "POST", "/api/v1/finance/statements/00000000-0000-0000-0000-000000000001/adjustments")]
    [InlineData("Applicant", "POST", "/api/v1/academic/registrar/curriculum/catalog/CS101")]
    [InlineData("Student", "GET", "/api/v1/academic/advising/00000000-0000-0000-0000-000000000001/advisees")]
    public async Task Regression_CrossRoleWriteActions_RemainBlockedForUnauthorizedPortals(string role, string method, string route)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt(role));
        if (method == "POST") request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        var response = await _client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("Category", "Regression")]
    public async Task Regression_HttpOnlyAuthTokenCookie_AuthenticatesAndEnforcesRolePolicy()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/finance/budgets/summary");
        request.Headers.Add("Cookie", $"AuthToken={UniversityErpApiFactory.CreateJwt("Student")}");

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [Trait("Category", "Regression")]
    [InlineData("/api/v1/finance/webhooks/banking")]
    [InlineData("/api/v1/finance/webhooks/gateway")]
    public async Task Regression_FinanceWebhooks_RejectMissingOrForgedHmacSignatureWith401(string route)
    {
        using var unsignedReq = new HttpRequestMessage(HttpMethod.Post, route)
        {
            Content = new StringContent("{\"referenceId\":\"S1\",\"bankReference\":\"B1\",\"status\":\"SUCCESS\",\"amount\":100}", Encoding.UTF8, "application/json")
        };
        var unsignedResp = await _client.SendAsync(unsignedReq);
        unsignedResp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        using var forgedReq = new HttpRequestMessage(HttpMethod.Post, route)
        {
            Content = new StringContent("{\"referenceId\":\"S1\",\"bankReference\":\"B1\",\"status\":\"SUCCESS\",\"amount\":100}", Encoding.UTF8, "application/json")
        };
        forgedReq.Headers.Add("X-Bank-Signature", "forged_signature_value");
        var forgedResp = await _client.SendAsync(forgedReq);
        forgedResp.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [Trait("Category", "Regression")]
    [InlineData(typeof(Finance.Presentation.Endpoints.BudgetsEndpoint), "Portal.Finance.Access")]
    [InlineData(typeof(Finance.Presentation.Endpoints.PaymentSessionEndpoint), "Portal.Payment.Access")]
    [InlineData(typeof(Finance.Presentation.Endpoints.EnrollmentFinanceEndpoint), "Portal.Payment.Access")]
    [InlineData(typeof(Admissions.Presentation.Endpoints.FacultyAdmissionsEndpoint), "Portal.Admission.Access")]
    [InlineData(typeof(Academic.Presentation.Endpoints.RegistrarController), "Portal.Registrar.Access")]
    [InlineData(typeof(Registrar.Presentation.Endpoints.RegisterCourseEndpoint), "Portal.Registrar.Access")]
    [InlineData(typeof(StudentInformation.Presentation.Endpoints.GetStudentInformationEndpoints), "Portal.StudentRead.Access")]
    [InlineData(typeof(AcademicScheduling.Presentation.Endpoints.AllocateRoomEndpoint), "Portal.Faculty.Access")]
    [InlineData(typeof(HumanResources.Presentation.Endpoints.OnboardEmployeeEndpoint), "Portal.Admin.Access")]
    [InlineData(typeof(Procurement.Presentation.Endpoints.CreatePurchaseOrderEndpoint), "Portal.Admin.Access")]
    [InlineData(typeof(StudentInformation.Presentation.Endpoints.AdvisingEndpoint), "Portal.Faculty.Access")]
    [InlineData(typeof(Admissions.Presentation.Endpoints.ApplicationsEndpoint), "Portal.ApplicantOrStaff.Access")]
    [InlineData(typeof(Finance.Presentation.Endpoints.CashTransactionsEndpoint), "Portal.Payment.Access")]
    [InlineData(typeof(Registrar.Presentation.Endpoints.ScheduleEndpoint), "Portal.FacultyOrRegistrar.Access")]
    [InlineData(typeof(Payroll.Presentation.Endpoints.PayrollRunsEndpoint), "Portal.Finance.Access")]
    public void Regression_ModuleAuthorizationConvention_AssignsExactPolicy(Type controllerType, string expectedPolicy)
    {
        var convention = new ModuleAuthorizationConvention();
        var model = new ControllerModel(controllerType.GetTypeInfo(), Array.Empty<object>());

        convention.Apply(model);

        var appliedPolicies = model.Filters
            .OfType<AuthorizeFilter>()
            .SelectMany(f => f.AuthorizeData ?? Enumerable.Empty<Microsoft.AspNetCore.Authorization.IAuthorizeData>())
            .Select(d => d.Policy)
            .ToList();

        appliedPolicies.Should().ContainSingle().Which.Should().Be(expectedPolicy);
    }

    [Fact]
    [Trait("Category", "Regression")]
    public async Task Regression_LmsEndpoint_AllowsStudentRead_AndRestrictsWritesToFaculty()
    {
        var convention = new ModuleAuthorizationConvention();
        var controllerType = typeof(LearningManagement.Presentation.Endpoints.LmsEndpoint);
        var model = new ControllerModel(controllerType.GetTypeInfo(), controllerType.GetCustomAttributes(true));

        foreach (var method in controllerType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            model.Actions.Add(new ActionModel(method, method.GetCustomAttributes(true)));
        }

        convention.Apply(model);

        var getAction = model.Actions.Single(a => a.ActionMethod.Name == "GetCourseContent");
        getAction.Filters.OfType<AuthorizeFilter>()
            .SelectMany(f => f.AuthorizeData ?? Enumerable.Empty<Microsoft.AspNetCore.Authorization.IAuthorizeData>())
            .Select(d => d.Policy)
            .Should().ContainSingle().Which.Should().Be("Portal.StudentRead.Access");

        foreach (var writeName in new[] { "CreateSyllabus", "AddModule", "AddContent" })
        {
            var writeAction = model.Actions.Single(a => a.ActionMethod.Name == writeName);
            writeAction.Filters.OfType<AuthorizeFilter>()
                .SelectMany(f => f.AuthorizeData ?? Enumerable.Empty<Microsoft.AspNetCore.Authorization.IAuthorizeData>())
                .Select(d => d.Policy)
                .Should().ContainSingle().Which.Should().Be("Portal.Faculty.Access");
        }

        using var postReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/academic/lms/courses/SEC-1/syllabus")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
        postReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Student"));
        var postResp = await _client.SendAsync(postReq);
        postResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("Category", "Regression")]
    public async Task Regression_PayrollEndpoint_AllowsFinance_AndBlocksStudent()
    {
        using var financeReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/payroll/records");
        financeReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Finance"));
        var financeResp = await _client.SendAsync(financeReq);
        financeResp.StatusCode.Should().Be(HttpStatusCode.OK);

        using var studentReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/payroll/records");
        studentReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Student"));
        var studentResp = await _client.SendAsync(studentReq);
        studentResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("Category", "Regression")]
    public async Task Regression_TrackA_PlatformGovernanceLibraryAndValidateSessionPolicies_EnforceFailClosedRbac()
    {
        // 1. Platform admin roles blocked for Student & Applicant, allowed for Admin
        using var studentRolesReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/platform/identity/admin/roles");
        studentRolesReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Student"));
        (await _client.SendAsync(studentRolesReq)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var adminRolesReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/platform/identity/admin/roles");
        adminRolesReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Admin"));
        (await _client.SendAsync(adminRolesReq)).StatusCode.Should().Be(HttpStatusCode.OK);

        // 2. Governance active workflows blocked for Student, allowed for Governance
        using var studentGovReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/governance/workflows/active");
        studentGovReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Student"));
        (await _client.SendAsync(studentGovReq)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var govReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/governance/workflows/active");
        govReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Governance"));
        (await _client.SendAsync(govReq)).StatusCode.Should().Be(HttpStatusCode.OK);

        // 3. Library split policy: Student can GET catalog, blocked from POST catalog; Librarian allowed
        using var studentLibGet = new HttpRequestMessage(HttpMethod.Get, "/api/v1/library/catalog");
        studentLibGet.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Student"));
        (await _client.SendAsync(studentLibGet)).StatusCode.Should().Be(HttpStatusCode.OK);

        using var studentLibPost = new HttpRequestMessage(HttpMethod.Post, "/api/v1/library/catalog")
        {
            Content = new StringContent("{\"title\":\"Clean Architecture\",\"author\":\"Robert Martin\",\"isbn\":\"978-0134494166\",\"itemType\":\"Book\"}", Encoding.UTF8, "application/json")
        };
        studentLibPost.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Student"));
        (await _client.SendAsync(studentLibPost)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var librarianLibPost = new HttpRequestMessage(HttpMethod.Post, "/api/v1/library/catalog")
        {
            Content = new StringContent("{\"title\":\"Clean Architecture\",\"author\":\"Robert Martin\",\"isbn\":\"978-0134494166\",\"itemType\":\"Book\"}", Encoding.UTF8, "application/json")
        };
        librarianLibPost.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Librarian"));
        (await _client.SendAsync(librarianLibPost)).StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.Created);

        // 4. ValidateSessionEndpoint returns 403 (not 500) on unknown portal target & enforces Platform policy
        using var unknownPortalReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/platform/identity/validate");
        unknownPortalReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Admin"));
        unknownPortalReq.Headers.Add("X-Portal-Target", "UnknownPortal");
        (await _client.SendAsync(unknownPortalReq)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var studentPlatformReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/platform/identity/validate");
        studentPlatformReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("Student"));
        studentPlatformReq.Headers.Add("X-Portal-Target", "Platform");
        (await _client.SendAsync(studentPlatformReq)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var platformAdminReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/platform/identity/validate");
        platformAdminReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UniversityErpApiFactory.CreateJwt("PlatformAdmin"));
        platformAdminReq.Headers.Add("X-Portal-Target", "Platform");
        (await _client.SendAsync(platformAdminReq)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Category", "Regression")]
    public async Task Regression_GlobalExceptionMiddleware_ExposesDetailsInTesting_AndRedactsInProduction()
    {
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new InvalidOperationException("Sensitive SQL detail"),
            NullLogger<GlobalExceptionMiddleware>.Instance);

        var devCtx = new DefaultHttpContext();
        devCtx.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(devCtx);
        devCtx.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        devCtx.Response.Body.Position = 0;
        using (var devDoc = await JsonDocument.ParseAsync(devCtx.Response.Body))
        {
            devDoc.RootElement.GetProperty("error").GetString().Should().Be("An unexpected error occurred.");
            devDoc.RootElement.GetProperty("details").GetString().Should().Be("Sensitive SQL detail");
        }

        var prodServices = new ServiceCollection()
            .AddSingleton<IHostEnvironment>(new StubHostEnvironment("Production"))
            .BuildServiceProvider();
        var prodCtx = new DefaultHttpContext { RequestServices = prodServices };
        prodCtx.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(prodCtx);
        prodCtx.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        prodCtx.Response.Body.Position = 0;
        using (var prodDoc = await JsonDocument.ParseAsync(prodCtx.Response.Body))
        {
            prodDoc.RootElement.GetProperty("error").GetString().Should().Be("An unexpected error occurred.");
            prodDoc.RootElement.TryGetProperty("details", out _).Should().BeFalse("Production responses must never leak internal exception messages");
        }
    }

    private sealed class StubHostEnvironment(string envName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = envName;
        public string ApplicationName { get; set; } = "UniversityErp.Api";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
