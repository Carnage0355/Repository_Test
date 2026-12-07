using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using TaskFlow.Api.Data;
using TaskFlow.Api.Endpoints;
using TaskFlow.Api.Security;
using TaskFlow.Api.Services.Abstractions;
using TaskFlow.Api.Services.Implementations;
using TaskFlow.Api.Services.Strategies;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("TaskFlowDb");
if (string.IsNullOrWhiteSpace(connectionString))
{
    connectionString = "Data Source=taskflow.db";
}

builder.Services.AddDbContext<TaskFlowDbContext>(options =>
    options.UseSqlite(connectionString));

// Konfiguracja JWT pobierana automatycznie z User Secrets / zmiennych środowiskowych
var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
builder.Services.Configure<JwtOptions>(jwtSection);
var jwtOptions = jwtSection.Get<JwtOptions>() ?? new JwtOptions();

if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey) || jwtOptions.SigningKey.Length < 32)
{
    throw new InvalidOperationException(
        "Brak poprawnego klucza 'Jwt:SigningKey' (min. 32 znaki). Skonfiguruj go w User Secrets.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("TaskWritePolicy", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("LeadArchitect", "SprintContributor"))
    .AddPolicy("ProjectGovernancePolicy", policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole("LeadArchitect")
              .RequireClaim("clearance_level", "L3"));

builder.Services.AddScoped<ITokenIssuerService, JwtTokenIssuerService>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// Dokumentacja OpenAPI 3.x + schemat zabezpieczeń Bearer JWT dla Swagger UI
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = "TaskFlow Engineering API";
        document.Info.Version = "v1";
        document.Info.Description = "Interfejs REST API do zarządzania projektami i zadaniami inżynierskimi z autoryzacją JWT (Role + Claims + Policy).";

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Wklej token JWT uzyskany z endpointu POST /api/auth/token."
        };

        return Task.CompletedTask;
    });
});

// Warstwa usług biznesowych; Scoped
builder.Services.AddScoped<IProjectBoardService, ProjectBoardService>();
builder.Services.AddScoped<ITaskWorkflowService, TaskWorkflowService>();

// Strategie walidacji przejść etapów; Singleton
builder.Services.AddSingleton<IStageTransitionStrategy, ActiveWorkStageStrategy>();
builder.Services.AddSingleton<IStageTransitionStrategy, VerificationStageStrategy>();

var app = builder.Build();

await DbInitializer.SeedAsync(app.Services);

app.UseHttpsRedirection();

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "TaskFlow Engineering API v1");
    options.DocumentTitle = "TaskFlow API — Swagger UI";
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapTasksMinimalEndpoints();

app.MapGet("/health", () => Results.Ok(new
{
    Service = "TaskFlow.Api",
    Status = "Healthy",
    TimestampUtc = DateTimeOffset.UtcNow
}))
.AllowAnonymous()
.WithTags("Diagnostics");

app.Run();