using System.Net;
using System.Net.Http.Json;
using Ksk.IntegrationTests.Infrastructure;
using Ksk.Modules.Iam.Application.Auth.Dtos;
using Npgsql;

namespace Ksk.IntegrationTests.Smoke;

[Collection(IntegrationTestCollection.Name)]
public sealed class PostgreSqlSmokeTests(PostgreSqlWebAppFixture fixture)
{
    [Fact]
    public async Task SeededDatabase_ShouldHaveAllSchemasTablesTriggersAndBaselineRows()
    {
        await using var conn = await fixture.OpenConnectionAsync();

        var schemaCount = await ExecuteScalarLongAsync(conn, """
            SELECT COUNT(*)
            FROM information_schema.schemata
            WHERE schema_name IN ('iam', 'catalog', 'ksk', 'billing', 'diagnostics', 'audit');
            """);
        Assert.Equal(6, schemaCount);

        var tableCount = await ExecuteScalarLongAsync(conn, """
            SELECT COUNT(*)
            FROM information_schema.tables
            WHERE table_schema IN ('iam', 'catalog', 'ksk', 'billing', 'diagnostics', 'audit')
              AND table_type = 'BASE TABLE';
            """);
        Assert.Equal(22, tableCount);

        var triggerCount = await ExecuteScalarLongAsync(conn, """
            SELECT COUNT(DISTINCT trigger_name)
            FROM information_schema.triggers
            WHERE trigger_schema IN ('iam', 'catalog', 'ksk', 'billing', 'diagnostics', 'audit');
            """);
        Assert.True(triggerCount >= 9, $"Expected at least 9 triggers, found {triggerCount}.");

        Assert.Equal(9, await ExecuteScalarLongAsync(conn, "SELECT COUNT(*) FROM iam.user_accounts WHERE id::text LIKE '00000001-0000-4000-8000-%';"));
        Assert.Equal(15, await ExecuteScalarLongAsync(conn, "SELECT COUNT(*) FROM iam.specialties WHERE id::text LIKE '00000003-0000-4000-8000-%';"));
        Assert.Equal(38, await ExecuteScalarLongAsync(conn, "SELECT COUNT(*) FROM catalog.clinical_parameter_defs WHERE id::text LIKE '00000006-0000-4000-8000-%';"));
        Assert.Equal(10, await ExecuteScalarLongAsync(conn, "SELECT COUNT(*) FROM diagnostics.diagnostic_services WHERE id::text LIKE '00000007-0000-4000-8000-%';"));
        Assert.Equal(5, await ExecuteScalarLongAsync(conn, "SELECT COUNT(*) FROM catalog.service_packages WHERE id::text LIKE '00000008-0000-4000-8000-%';"));
        Assert.Equal(7, await ExecuteScalarLongAsync(conn, "SELECT COUNT(*) FROM ksk.exam_cases WHERE id::text LIKE '00000014-0000-4000-8000-%';"));
    }

    [Theory]
    [InlineData("admin", "ADMIN")]
    [InlineData("letan01", "RECEPTIONIST")]
    [InlineData("thungan01", "CASHIER")]
    [InlineData("dieuduong01", "NURSE")]
    [InlineData("bs.noi01", "CONCLUDING_DOCTOR")]
    [InlineData("cls.khoa01", "LAB_TECH")]
    public async Task LoginAndGetCurrentUser_ShouldSucceed_ForAllSixCoreRoles(
        string username,
        string expectedRole)
    {
        using var client = await fixture.CreateAuthenticatedClientAsync(username);

        var response = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var me = await response.Content.ReadFromJsonAsync<CurrentUserResponse>(PostgreSqlWebAppFixture.JsonOptions);
        Assert.NotNull(me);
        Assert.Equal(username, me.Username);
        Assert.Contains(expectedRole, me.Roles);

        if (username == "bs.noi01")
        {
            Assert.NotNull(me.Practitioner);
            Assert.True(me.Practitioner.CanConcludeKsk);
            Assert.Equal(8, me.Practitioner.AuthorizedLeafSpecialties.Count);
        }
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ShouldReturn401ProblemDetails()
    {
        using var client = fixture.CreateAnonymousClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { username = "admin", password = "WrongPassword!123" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("status", body);
    }

    private static async Task<long> ExecuteScalarLongAsync(NpgsqlConnection conn, string sql)
    {
        await using var cmd = new NpgsqlCommand(sql, conn);
        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt64(result);
    }
}
