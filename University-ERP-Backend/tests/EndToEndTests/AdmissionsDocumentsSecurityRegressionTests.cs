namespace UniversityErp.Tests.EndToEnd;

using System;
using System.Collections.Generic;
using System.IO;
using Admissions.Presentation.Endpoints;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

[Trait("Category", "Regression")]
[Trait("Category", "Security")]
public sealed class AdmissionsDocumentsSecurityRegressionTests
{
    private static DocumentsEndpoint CreateEndpoint(string storageRoot)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:AdmissionsRoot"] = storageRoot
            })
            .Build();

        return new DocumentsEndpoint(NullLogger<DocumentsEndpoint>.Instance, config)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    [Theory]
    [InlineData("../../appsettings.json")]
    [InlineData("..\\..\\appsettings.json")]
    [InlineData("nested/secret.pdf")]
    [InlineData("nested\\secret.pdf")]
    [InlineData("report.pdf\r\nX-Injected: evil")]
    [InlineData("report.pdf\"; filename=\"evil.exe")]
    public void GetDocument_RejectsPathTraversalAndHeaderInjection_With400BadRequest(string maliciousFileName)
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"admissions-doc-sec-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        try
        {
            var endpoint = CreateEndpoint(tempRoot);

            var result = endpoint.GetDocument(maliciousFileName);

            result.Should().BeOfType<BadRequestObjectResult>();
            endpoint.Response.Headers.ContainsKey("Content-Disposition").Should().BeFalse();
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public void GetDocument_ServesPhysicalFileInsideConfiguredRoot_WithSafeContentDisposition()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"admissions-doc-ok-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempRoot);
        var filePath = Path.Combine(tempRoot, "transcript-2026.pdf");
        File.WriteAllText(filePath, "%PDF-1.4\n%%EOF\n");

        try
        {
            var endpoint = CreateEndpoint(tempRoot);

            var result = endpoint.GetDocument("transcript-2026.pdf");

            var physical = result.Should().BeOfType<PhysicalFileResult>().Subject;
            physical.FileName.Should().Be(Path.GetFullPath(filePath));
            physical.ContentType.Should().Be("application/pdf");
            endpoint.Response.Headers.ContentDisposition.ToString().Should().Contain("transcript-2026.pdf");
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }
}
