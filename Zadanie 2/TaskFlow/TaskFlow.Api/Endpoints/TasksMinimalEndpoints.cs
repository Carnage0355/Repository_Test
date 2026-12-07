using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Services.Abstractions;
using TaskFlow.Api.Services.Results;

namespace TaskFlow.Api.Endpoints;

public static class TasksMinimalEndpoints
{
    public static RouteGroupBuilder MapTasksMinimalEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/minimal/tasks")
            .RequireAuthorization()
            .WithTags("Tasks (Minimal API)");

        group.MapGet("/", async (
            [FromQuery] WorkStage? stage,
            [FromQuery] TaskPriority? priority,
            [FromQuery] Guid? projectId,
            ITaskWorkflowService taskWorkflowService,
            CancellationToken cancellationToken) =>
        {
            var tasks = await taskWorkflowService.GetAllTasksAsync(
                stage,
                priority,
                projectId,
                cancellationToken);

            return Results.Ok(tasks);
        });

        group.MapGet("/{id:guid}", async (
            Guid id,
            ITaskWorkflowService taskWorkflowService,
            CancellationToken cancellationToken) =>
        {
            var result = await taskWorkflowService.GetTaskByIdAsync(id, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : MapMinimalError(result.Error!);
        });

        group.MapPost("/", async (
            [FromBody] CreateTaskRequest request,
            ITaskWorkflowService taskWorkflowService,
            CancellationToken cancellationToken) =>
        {
            var result = await taskWorkflowService.CreateStandaloneTaskAsync(request, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/minimal/tasks/{result.Value!.Id}", result.Value)
                : MapMinimalError(result.Error!);
        });

        return group;
    }

    private static IResult MapMinimalError(ServiceError error) =>
        error.Type switch
        {
            ServiceErrorType.NotFound => Results.NotFound(new { message = error.Message }),
            ServiceErrorType.Conflict => Results.Conflict(new { message = error.Message }),
            ServiceErrorType.Validation => Results.BadRequest(new { message = error.Message }),
            _ => Results.BadRequest(new { message = error.Message })
        };
}