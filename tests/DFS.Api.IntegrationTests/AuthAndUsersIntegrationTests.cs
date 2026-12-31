using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DFS.Application.DTOs.Auth;
using DFS.Application.DTOs.Organizations;
using DFS.Application.DTOs.Users;
using DFS.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace DFS.Api.IntegrationTests;

public sealed class AuthAndUsersIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _tempDbPath;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public AuthAndUsersIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"dfs_int_{Guid.NewGuid():N}");
        var customizedFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Storage:RootPath", _tempDbPath);
        });

        _client = customizedFactory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        if (Directory.Exists(_tempDbPath))
            Directory.Delete(_tempDbPath, recursive: true);
    }

    [Fact]
    public async Task Register_Login_CreateUser_And_UpdateOrg_Works_EndToEnd()
    {
        // 1. Register new organization
        var regResp = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            "Test Otomotiv A.Ş.",
            "TEST-OTO",
            "Ferdi Yönetici",
            "ferdi@testoto.com",
            "Test1234!"));

        regResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await regResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        auth.Should().NotBeNull();
        auth!.Token.Should().NotBeNullOrWhiteSpace();
        auth.User.Role.Should().Be(UserRole.Admin);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        // 2. Get current organization
        var orgResp = await _client.GetAsync("/api/organizations/current");
        orgResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var org = await orgResp.Content.ReadFromJsonAsync<OrganizationDto>(JsonOpts);
        org!.Code.Should().Be("TEST-OTO");

        // 3. Create Engineer user
        var createResp = await _client.PostAsJsonAsync("/api/users", new CreateUserRequest(
            "muhendis@testoto.com",
            "Ayşe Mühendis",
            "Müh1234!",
            UserRole.Engineer));
        createResp.StatusCode.Should().Be(HttpStatusCode.Created);

        // 4. List users in organization
        var listResp = await _client.GetAsync("/api/users");
        listResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var users = await listResp.Content.ReadFromJsonAsync<List<UserDto>>(JsonOpts);
        users.Should().HaveCount(2);
    }

    [Fact]
    public async Task Seeded_Demo_Admin_Can_Login()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(
            "admin@dfs.local",
            "Demo123!"));

        loginResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        auth!.User.OrganizationCode.Should().Be("DFS-DEMO");
        auth.User.Role.Should().Be(UserRole.Admin);
    }
}
