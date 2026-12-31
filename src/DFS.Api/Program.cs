using System.Text;
using System.Text.Json.Serialization;
using DFS.Api.Hubs;
using DFS.Api.Middleware;
using DFS.Api.Security;
using DFS.Api.Services;
using DFS.Application.Interfaces;
using DFS.Application.Services;
using DFS.Infrastructure.Persistence;
using DFS.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Storage path inside IIS / project directory
string storageRelative = builder.Configuration["Storage:RootPath"] ?? Path.Combine("App_Data", "db");
string storageFullPath = Path.IsPathRooted(storageRelative)
    ? storageRelative
    : Path.Combine(builder.Environment.ContentRootPath, storageRelative);

builder.Services.AddSingleton<IJsonDataStore>(_ => new JsonDataStore(storageFullPath));
builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
builder.Services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddTransient<JsonMigrationRunner>();
builder.Services.AddTransient<SeedDataService>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantContext, HttpTenantContext>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IOrganizationService, OrganizationService>();
builder.Services.AddScoped<IFactoryService, FactoryService>();
builder.Services.AddScoped<ILayoutService, LayoutService>();
builder.Services.AddScoped<IMachineService, MachineService>();
builder.Services.AddScoped<IWorkCenterService, WorkCenterService>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IShiftService, ShiftService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IWorkOrderService, WorkOrderService>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
builder.Services.AddScoped<FactorySnapshotBuilder>();
builder.Services.AddScoped<IScenarioService, ScenarioService>();
builder.Services.AddSingleton<SimulationBackgroundManager>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<SimulationBackgroundManager>());

builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

string jwtSecret = builder.Configuration["Jwt:SecretKey"]
    ?? "DFS-Digital-Factory-Simulator-JWT-Secret-Key-2026!";
string jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "DFS.Api";
string jwtAudience = builder.Configuration["Jwt:Audience"] ?? "DFS.Client";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Ensure App_Data/logs exists for IIS stdout/app logs
Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "App_Data", "logs"));

// Run JSON migrations & initial seed
using (var scope = app.Services.CreateScope())
{
    var migrator = scope.ServiceProvider.GetRequiredService<JsonMigrationRunner>();
    await migrator.RunAsync();

    var seeder = scope.ServiceProvider.GetRequiredService<SeedDataService>();
    await seeder.SeedAsync();
}

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<SimulationHub>("/hubs/simulation");
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }
