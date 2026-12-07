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
public sealed class ProjectsController(
    IProjectBoardService projectBoardService,
    ITaskWorkflowService taskWorkflowService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectSummaryDto>>> GetProjects(
        [FromQuery] bool includeArchived = false,
        CancellationToken cancellationToken = default)
    {
        var projects = await projectBoardService.GetProjectsAsync(includeArchived, cancellationToken);
        return Ok(projects);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectBoardDto>> GetProjectBoard(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await projectBoardService.GetProjectBoardAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("{id:guid}/tasks")]
    public async Task<ActionResult<IReadOnlyList<TaskItemDto>>> GetProjectTasksByStage(
        Guid id,
        [FromQuery] WorkStage? stage = null,
        CancellationToken cancellationToken = default)
    {
        var result = await taskWorkflowService.GetTasksByStageAsync(id, stage, cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Roles = "LeadArchitect")]
    [HttpPost]
    public async Task<ActionResult<ProjectBoardDto>> CreateProject(
        [FromBody] CreateProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await projectBoardService.CreateProjectAsync(request, cancellationToken);
        if (!result.IsSuccess)
        {
            return MapError(result.Error!);
        }

        return CreatedAtAction(
            nameof(GetProjectBoard),
            new { id = result.Value!.Id },
            result.Value);
    }

    [Authorize(Policy = "TaskWritePolicy")]
    [HttpPost("{id:guid}/tasks")]
    public async Task<ActionResult<TaskItemDto>> CreateTask(
        Guid id,
        [FromBody] CreateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await taskWorkflowService.CreateTaskAsync(id, request, cancellationToken);
        if (!result.IsSuccess)
        {
            return MapError(result.Error!);
        }

        return CreatedAtAction(
            nameof(GetProjectBoard),
            new { id },
            result.Value);
    }

    [Authorize(Policy = "TaskWritePolicy")]
    [HttpPut("tasks/{taskId:guid}")]
    public async Task<ActionResult<TaskItemDto>> UpdateTask(
        Guid taskId,
        [FromBody] UpdateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await taskWorkflowService.UpdateTaskAsync(taskId, request, cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Roles = "LeadArchitect")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteProject(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await projectBoardService.DeleteProjectAsync(id, cancellationToken);
        return result.IsSuccess ? NoContent() : MapError(result.Error!);
    }

    [Authorize(Policy = "ProjectGovernancePolicy")]
    [HttpDelete("tasks/{taskId:guid}")]
    public async Task<IActionResult> DeleteTask(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var result = await taskWorkflowService.DeleteTaskAsync(taskId, cancellationToken);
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