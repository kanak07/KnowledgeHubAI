using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using KnowledgeHub.Application.Abstractions;
using KnowledgeHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;

namespace KnowledgeHub.IntegrationTests;

public sealed class KnowledgeHubApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("pgvector/pgvector:pg16")
        .WithDatabase("knowledgehub")
        .WithUsername("knowledgehub")
        .WithPassword("knowledgehub")
        .Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("Database:ApplyMigrations", "true");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<KnowledgeHubDbContext>>();
            services.RemoveAll<KnowledgeHubDbContext>();
            services.RemoveAll<IApplicationDbContext>();

            services.AddDbContext<KnowledgeHubDbContext>(options =>
                options.UseNpgsql(_postgres.GetConnectionString()).UseSnakeCaseNamingConvention());
            services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<KnowledgeHubDbContext>());
        });
    }
}

public class AuthFlowTests : IClassFixture<KnowledgeHubApiFactory>
{
    private readonly KnowledgeHubApiFactory _factory;

    public AuthFlowTests(KnowledgeHubApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Register_login_refresh_and_reuse_are_enforced()
    {
        var client = _factory.CreateClient();
        var email = $"ada-{Guid.NewGuid():N}@acme.test";

        var register = await client.PostAsJsonAsync("/api/auth/register", new
        {
            tenantName = "Acme",
            email,
            password = "Password1"
        });
        Assert.True(register.IsSuccessStatusCode, await register.Content.ReadAsStringAsync());
        var registered = await register.Content.ReadFromJsonAsync<AuthPayload>();
        Assert.NotNull(registered);
        Assert.Equal("Admin", registered.User.Role);
        Assert.Equal("Acme", registered.User.TenantName);
        Assert.Equal(email, registered.User.Email);

        var duplicate = await client.PostAsJsonAsync("/api/auth/register", new
        {
            tenantName = "Other",
            email,
            password = "Password1"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var rejected = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "WrongPassword1"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "Password1"
        });
        Assert.True(login.IsSuccessStatusCode, await login.Content.ReadAsStringAsync());
        var loggedIn = await login.Content.ReadFromJsonAsync<AuthPayload>();
        Assert.NotNull(loggedIn);

        var me = _factory.CreateClient();
        me.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loggedIn.AccessToken);
        var profile = await me.GetFromJsonAsync<UserPayload>("/api/auth/me");
        Assert.NotNull(profile);
        Assert.Equal(email, profile.Email);
        Assert.Equal(loggedIn.User.TenantId, profile.TenantId);

        var anonymous = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var refreshed = await client.PostAsJsonAsync("/api/auth/refresh", new
        {
            refreshToken = loggedIn.RefreshToken
        });
        Assert.True(refreshed.IsSuccessStatusCode, await refreshed.Content.ReadAsStringAsync());
        var rotated = await refreshed.Content.ReadFromJsonAsync<AuthPayload>();
        Assert.NotNull(rotated);
        Assert.NotEqual(loggedIn.RefreshToken, rotated.RefreshToken);

        var reused = await client.PostAsJsonAsync("/api/auth/refresh", new
        {
            refreshToken = loggedIn.RefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);

        var afterReuse = await client.PostAsJsonAsync("/api/auth/refresh", new
        {
            refreshToken = rotated.RefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Register_rejects_a_weak_password()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            tenantName = "Acme",
            email = "ada@acme.test",
            password = "short"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private sealed record AuthPayload(
        string AccessToken,
        string RefreshToken,
        DateTimeOffset AccessTokenExpiresAt,
        UserPayload User);

    private sealed record UserPayload(Guid Id, Guid TenantId, string TenantName, string Email, string Role);
}
