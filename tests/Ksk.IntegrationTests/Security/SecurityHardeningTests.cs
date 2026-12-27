using System.Net;
using System.Net.Http.Headers;
using Ksk.IntegrationTests.Infrastructure;

namespace Ksk.IntegrationTests.Security;

[Collection(IntegrationTestCollection.Name)]
public sealed class SecurityHardeningTests(PostgreSqlWebAppFixture fixture)
{
    [Fact]
    public async Task ApiResponses_ShouldIncludeMandatoryOwaspSecurityHeaders()
    {
        using var client = await fixture.CreateAuthenticatedClientAsync("admin");

        var response = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.True(response.Headers.TryGetValues("X-Content-Type-Options", out var nosniff));
        Assert.Contains("nosniff", nosniff);

        Assert.True(response.Headers.TryGetValues("X-Frame-Options", out var frameOptions));
        Assert.Contains("DENY", frameOptions);

        Assert.True(response.Headers.TryGetValues("Referrer-Policy", out var referrerPolicy));
        Assert.Contains("strict-origin-when-cross-origin", referrerPolicy);

        Assert.True(response.Headers.TryGetValues("X-Permitted-Cross-Domain-Policies", out var crossDomain));
        Assert.Contains("none", crossDomain);

        Assert.True(response.Headers.Contains("Permissions-Policy"));
    }

    [Theory]
    [InlineData("fake.xlsx", "not a real zip archive")]
    [InlineData("employees.txt", "089195001122,Test User")]
    public async Task BatchImportValidate_WithInvalidFileFormatOrExtension_ShouldReturn400WithoutLeakingInternals(
        string fileName,
        string payloadText)
    {
        using var receptionistClient = await fixture.CreateAuthenticatedClientAsync("letan01");
        var contract = await IntegrationTestHelpers.CreateCorporateContractAsync(receptionistClient);

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(payloadText));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(fileContent, "file", fileName);

        var response = await receptionistClient.PostAsync(
            $"/api/v1/corporate-contracts/{contract.Id}/batch-imports/validate",
            form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("BatchImport.InvalidExcelFormat", await IntegrationTestHelpers.ReadProblemCodeAsync(response));

        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ClosedXML", body, StringComparison.OrdinalIgnoreCase);
    }
}
