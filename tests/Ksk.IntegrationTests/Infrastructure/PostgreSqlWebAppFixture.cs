using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ksk.Modules.Iam.Application.Auth.Dtos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Ksk.IntegrationTests.Infrastructure;

public sealed class PostgreSqlWebAppFixture : IAsyncLifetime
{
    public const string DefaultDemoPassword = "Ksk@2026!";
    public const string TestJwtSecretKey = "Ksk_Phase5_IntegrationTest_Jwt_SecretKey_2026_Min32Bytes!";
    public const string TestJwtIssuer = "HealthCheck.Ksk.Api";
    public const string TestJwtAudience = "HealthCheck.Ksk.Client";

    private static int _cccdCounter = 1000;

    private PostgreSqlContainer? _container;
    private WebApplicationFactory<Program>? _factory;
    private string? _originalEnvironment;
    private string? _originalConnectionString;
    private string? _originalJwtSecretKey;
    private string? _originalJwtIssuer;
    private string? _originalJwtAudience;

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string ConnectionString { get; private set; } = string.Empty;

    public bool IsUsingExternalDatabase { get; private set; }

    public async Task InitializeAsync()
    {
        var overrideCs = Environment.GetEnvironmentVariable("KSK_INTEGRATION_TEST_CS");
        if (!string.IsNullOrWhiteSpace(overrideCs))
        {
            var csBuilder = new NpgsqlConnectionStringBuilder(overrideCs);
            if (string.Equals(csBuilder.Database, "health_check_db", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "KSK_INTEGRATION_TEST_CS MUST NOT point to the protected 'health_check_db' database.");
            }

            ConnectionString = overrideCs;
            IsUsingExternalDatabase = true;
        }
        else
        {
            _container = new PostgreSqlBuilder("postgres:17-alpine")
                .WithDatabase("ksk_integration_test")
                .WithUsername("postgres")
                .WithPassword("ksk_test_pwd_2026")
                .Build();

            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();
        }

        await InitializeDatabaseScriptsAsync();

        // Capture existing environment variables and override BEFORE constructing WebApplicationFactory
        // so Program.cs never loads appsettings.Development.json or binds health_check_db.
        _originalEnvironment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        _originalConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__HealthCheckDb");
        _originalJwtSecretKey = Environment.GetEnvironmentVariable("Jwt__SecretKey");
        _originalJwtIssuer = Environment.GetEnvironmentVariable("Jwt__Issuer");
        _originalJwtAudience = Environment.GetEnvironmentVariable("Jwt__Audience");

        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("ConnectionStrings__HealthCheckDb", ConnectionString);
        Environment.SetEnvironmentVariable("Jwt__SecretKey", TestJwtSecretKey);
        Environment.SetEnvironmentVariable("Jwt__Issuer", TestJwtIssuer);
        Environment.SetEnvironmentVariable("Jwt__Audience", TestJwtAudience);

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureAppConfiguration((_, configBuilder) =>
                {
                    configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:HealthCheckDb"] = ConnectionString,
                        ["Jwt:SecretKey"] = TestJwtSecretKey,
                        ["Jwt:Issuer"] = TestJwtIssuer,
                        ["Jwt:Audience"] = TestJwtAudience
                    });
                });
            });
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", _originalEnvironment);
        Environment.SetEnvironmentVariable("ConnectionStrings__HealthCheckDb", _originalConnectionString);
        Environment.SetEnvironmentVariable("Jwt__SecretKey", _originalJwtSecretKey);
        Environment.SetEnvironmentVariable("Jwt__Issuer", _originalJwtIssuer);
        Environment.SetEnvironmentVariable("Jwt__Audience", _originalJwtAudience);

        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    public HttpClient CreateAnonymousClient()
    {
        if (_factory is null)
        {
            throw new InvalidOperationException("Test fixture has not been initialized.");
        }

        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync(
        string username,
        string password = DefaultDemoPassword)
    {
        var client = CreateAnonymousClient();
        var loginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { username, password });

        if (!loginResponse.IsSuccessStatusCode)
        {
            var body = await loginResponse.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Login failed for '{username}' with status {(int)loginResponse.StatusCode}: {body}");
        }

        var payload = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions)
            ?? throw new InvalidOperationException($"Empty login response for '{username}'.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", payload.AccessToken);

        return client;
    }

    public async Task<NpgsqlConnection> OpenConnectionAsync()
    {
        var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        return conn;
    }

    public static string NextUniqueCccd()
    {
        var seq = Interlocked.Increment(ref _cccdCounter);
        return $"089{seq:D9}";
    }

    public static string NextUniqueSuffix()
    {
        return Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
    }

    private async Task InitializeDatabaseScriptsAsync()
    {
        var repoRoot = FindRepositoryRoot();
        var schemaPath = Path.Combine(repoRoot, "database", "01_schema.sql");
        var seedPath = Path.Combine(repoRoot, "database", "02_seed_mau03.sql");

        var schemaSql = await File.ReadAllTextAsync(schemaPath);
        var seedSql = await File.ReadAllTextAsync(seedPath);

        await using var conn = await OpenConnectionAsync();

        await using (var schemaCmd = new NpgsqlCommand(schemaSql, conn))
        {
            schemaCmd.CommandTimeout = 120;
            await schemaCmd.ExecuteNonQueryAsync();
        }

        await using (var seedCmd = new NpgsqlCommand(seedSql, conn))
        {
            seedCmd.CommandTimeout = 120;
            await seedCmd.ExecuteNonQueryAsync();
        }
    }

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "HealthCheck.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate HealthCheck.slnx repository root.");
    }
}
