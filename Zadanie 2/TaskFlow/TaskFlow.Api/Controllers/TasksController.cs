using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Services.Abstractions;
using TaskFlow.Api.Services.Results;

namespace TaskFlow.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class TasksController(ITaskWorkflowService taskWorkflowService) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Pobranie listy zadań z opcjonalnym filtrowaniem")]
    [ProducesResponseType(typeof(IReadOnlyList<TaskDetailsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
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
    [EndpointSummary("Pobranie szczegółów zadania po identyfikatorze")]
    [ProducesResponseType(typeof(TaskDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDetailsDto>> GetTaskById(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await taskWorkflowService.GetTaskByIdAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Policy = "TaskWritePolicy")]
    [HttpPost]
    [EndpointSummary("Utworzenie nowego zadania w projekcie")]
    [ProducesResponseType(typeof(TaskDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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

    [Authorize(Policy = "TaskWritePolicy")]
    [HttpPut("{id:guid}")]
    [EndpointSummary("Aktualizacja danych oraz etapu zadania")]
    [ProducesResponseType(typeof(TaskDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskDetailsDto>> UpdateTask(
        Guid id,
        [FromBody] UpdateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await taskWorkflowService.UpdateTaskDetailsAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Policy = "ProjectGovernancePolicy")]
    [HttpDelete("{id:guid}")]
    [EndpointSummary("Usunięcie zadania (wymaga roli LeadArchitect oraz poziomu L3)")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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