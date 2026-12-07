using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Services.Abstractions;
using TaskFlow.Api.Services.Results;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class TasksController(ITaskWorkflowService taskWorkflowService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TaskDetailsDto>>> GetTasks(
        [FromQuery] WorkStage? stage = null,
        [FromQuery] TaskPriority? priority = null,
        [FromQuery] Guid? projectId = null,
        CancellationToken cancellationToken = default)
    {
        var tasks = await taskWorkflowService.GetAllTasksAsync(
            stage,
            priority,
            projectId,
            cancellationToken);

        return Ok(tasks);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaskDetailsDto>> GetTaskById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await taskWorkflowService.GetTaskByIdAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    public async Task<ActionResult<TaskDetailsDto>> CreateTask(
        [FromBody] CreateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await taskWorkflowService.CreateStandaloneTaskAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return MapError(result.Error!);
        }

        return CreatedAtAction(
            nameof(GetTaskById),
            new { id = result.Value!.Id },
            result.Value);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TaskDetailsDto>> UpdateTask(
        Guid id,
        [FromBody] UpdateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await taskWorkflowService.UpdateTaskDetailsAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteTask(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await taskWorkflowService.DeleteTaskAsync(id, cancellationToken);
        return result.IsSuccess ? NoContent() : MapError(result.Error!);
    }

    private ActionResult<T> ToActionResult<T>(ServiceResult<T> result) =>
        result.IsSuccess ? Ok(result.Value) : MapError(result.Error!);

    private ActionResult MapError(ServiceError error) =>
        error.Type switch
        {
            ServiceErrorType.NotFound => NotFound(new { message = error.Message }),
            ServiceErrorType.Conflict => Conflict(new { message = error.Message }),
            ServiceErrorType.Validation => BadRequest(new { message = error.Message }),
            _ => BadRequest(new { message = error.Message })
        };
}