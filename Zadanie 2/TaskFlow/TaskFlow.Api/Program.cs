using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using TaskFlow.Api.Data;
using TaskFlow.Api.Endpoints;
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

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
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
app.MapControllers();
app.MapTasksMinimalEndpoints();

app.MapGet("/health", () => Results.Ok(new
{
    Service = "TaskFlow.Api",
    Status = "Healthy",
    TimestampUtc = DateTimeOffset.UtcNow
}));

app.Run();