using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Xunit;

namespace LeafLine.Tests;

/// <summary>
/// Hosts the real app against a PostgreSQL test database. Startup runs the real migrations and seeding.
/// Requests can act as a chosen user through the X-Test-User and X-Test-Role headers (see TestHeaderAuthHandler).
/// </summary>
public sealed class TestApp : WebApplicationFactory<Program>
{
    private readonly string _connection;

    public TestApp(string connection) => _connection = connection;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", _connection);
        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options => options.DefaultAuthenticateScheme = TestHeaderAuthHandler.Scheme)
                .AddScheme<AuthenticationSchemeOptions, TestHeaderAuthHandler>(TestHeaderAuthHandler.Scheme, _ => { });
        });
    }
}

/// <summary>Signs a request in as the user named in X-Test-User. Without the header the request is anonymous.</summary>
public sealed class TestHeaderAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Scheme = "TestHeader";

    public TestHeaderAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-User", out var userId) || string.IsNullOrEmpty(userId))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, userId.ToString())
        };
        if (Request.Headers.TryGetValue("X-Test-Role", out var role) && !string.IsNullOrEmpty(role))
            claims.Add(new Claim(ClaimTypes.Role, role.ToString()));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme)));
    }
}

/// <summary>
/// Shared database setup. Set LEAFLINE_TEST_CONNECTION to a connection string for a database whose name contains "test".
/// When it is not set, the database tests are skipped and the reason is shown in the results.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    public const string SkipReason =
        "Set LEAFLINE_TEST_CONNECTION to a PostgreSQL test database (name containing 'test') to run database tests.";

    public TestApp? App { get; private set; }

    public Task InitializeAsync()
    {
        var connection = Environment.GetEnvironmentVariable("LEAFLINE_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
            return Task.CompletedTask;

        var databaseName = new NpgsqlConnectionStringBuilder(connection).Database ?? string.Empty;
        if (!databaseName.Contains("test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "LEAFLINE_TEST_CONNECTION must name a database whose name contains 'test'. The tests refuse to run against other databases.");

        App = new TestApp(connection);
        _ = App.Server; // starts the host, which applies the migrations and seeding
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        App?.Dispose();
        return Task.CompletedTask;
    }
}
