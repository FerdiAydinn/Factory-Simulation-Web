using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DFS.Application.DTOs.Auth;
using DFS.Application.DTOs.Production;
using DFS.Application.DTOs.Resources;
using DFS.Domain.Enums;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace DFS.Api.IntegrationTests;

public sealed class HrIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly string _tempDbPath;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public HrIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"dfs_hr_int_{Guid.NewGuid():N}");
        _client = factory.WithWebHostBuilder(b => b.UseSetting("Storage:RootPath", _tempDbPath)).CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        if (Directory.Exists(_tempDbPath))
            Directory.Delete(_tempDbPath, recursive: true);
    }

    [Fact]
    public async Task Employees_Shifts_Absences_And_Qualified_Matching_Work_EndToEnd()
    {
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("muhendis@dfs.local", "Demo123!"));
        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);

        var shifts = await _client.GetFromJsonAsync<List<ShiftDto>>("/api/shifts", JsonOpts);
        shifts.Should().HaveCount(2);

        var employees = await _client.GetFromJsonAsync<List<EmployeeDto>>("/api/employees", JsonOpts);
        employees.Should().HaveCount(3);

        var machines = await _client.GetFromJsonAsync<List<MachineDto>>("/api/machines", JsonOpts);
        var cnc = machines!.First(m => m.Code == "CNC-01");

        var qualified = await _client.GetFromJsonAsync<List<EmployeeDto>>($"/api/employees/qualified?machineId={cnc.Id}", JsonOpts);
        qualified!.Should().NotBeEmpty();
        qualified.Should().OnlyContain(e => e.SkillLevel >= cnc.MinOperatorSkillLevel);

        var absResp = await _client.PostAsJsonAsync($"/api/employees/{employees![0].Id}/absences", new AddAbsenceRequest(
            AbsenceType.AnnualLeave, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12), "Yıllık İzin"));
        absResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var updatedEmp = await absResp.Content.ReadFromJsonAsync<EmployeeDto>(JsonOpts);
        updatedEmp!.Absences.Should().ContainSingle();
    }
}
