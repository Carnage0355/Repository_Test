using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Domain.Entities;
using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProjectsController(TaskFlowDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// READ + LINQ #1 (AsNoTracking): Pobiera listê projektów z filtrowaniem i projekcj¹ DTO.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectSummaryDto>>> GetProjects(
        [FromQuery] bool includeArchived = false,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Projects.AsNoTracking();

        if (!includeArchived)
        {
            query = query.Where(p => !p.IsArchived);
        }

        var projects = await query
            .OrderBy(p => p.Code)
            .Select(p => new ProjectSummaryDto(
                p.Id,
                p.Code,
                p.Name,
                p.Summary,
                p.TargetReleaseDate,
                p.IsArchived,
                p.Tasks.Count))
            .ToListAsync(cancellationToken);

        return Ok(projects);
    }

    /// <summary>
    /// READ + LINQ #2 (AsNoTracking + Include/ThenInclude): Pobiera pe³n¹ tablicê projektu z zadaniami i komentarzami.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectBoardDto>> GetProjectBoard(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var project = await dbContext.Projects
            .AsNoTracking()
            .Include(p => p.Tasks)
                .ThenInclude(t => t.Comments)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (project is null)
        {
            return NotFound(new { Message = $"Nie znaleziono projektu o identyfikatorze {id}." });
        }

        var board = new ProjectBoardDto(
            project.Id,
            project.Code,
            project.Name,
            project.Summary,
            project.TargetReleaseDate,
            project.IsArchived,
            project.Tasks
                .OrderBy(t => t.ReferenceNumber)
                .Select(t => new TaskItemDto(
                    t.Id,
                    t.ReferenceNumber,
                    t.Title,
                    t.AcceptanceCriteria,
                    t.Stage,
                    t.Priority,
                    t.AssigneeHandle,
                    t.EstimatedHours,
                    t.Comments
                        .OrderBy(c => c.PostedAtUtc)
                        .Select(c => new CommentDto(
                            c.Id,
                            c.Body,
                            c.AuthorHandle,
                            c.IsInternalNote,
                            c.PostedAtUtc,
                            c.EditedAtUtc))
                        .ToList()))
                .ToList());

        return Ok(board);
    }

    /// <summary>
    /// READ + LINQ #3 (AsNoTracking): Filtruje zadania projektu po etapie prac i sortuje po priorytecie.
    /// </summary>
    [HttpGet("{id:guid}/tasks")]
    public async Task<ActionResult<IReadOnlyList<TaskItemDto>>> GetProjectTasksByStage(
        Guid id,
        [FromQuery] WorkStage? stage = null,
        CancellationToken cancellationToken = default)
    {
        var projectExists = await dbContext.Projects
            .AsNoTracking()
            .AnyAsync(p => p.Id == id, cancellationToken);

        if (!projectExists)
        {
            return NotFound(new { Message = $"Nie znaleziono projektu o identyfikatorze {id}." });
        }

        var tasksQuery = dbContext.Tasks
            .AsNoTracking()
            .Include(t => t.Comments)
            .Where(t => t.ProjectId == id);

        if (stage.HasValue)
        {
            tasksQuery = tasksQuery.Where(t => t.Stage == stage.Value);
        }

        var tasks = await tasksQuery
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.ReferenceNumber)
            .ToListAsync(cancellationToken);

        var result = tasks
            .Select(t => new TaskItemDto(
                t.Id,
                t.ReferenceNumber,
                t.Title,
                t.AcceptanceCriteria,
                t.Stage,
                t.Priority,
                t.AssigneeHandle,
                t.EstimatedHours,
                t.Comments
                    .OrderBy(c => c.PostedAtUtc)
                    .Select(c => new CommentDto(
                        c.Id,
                        c.Body,
                        c.AuthorHandle,
                        c.IsInternalNote,
                        c.PostedAtUtc,
                        c.EditedAtUtc))
                    .ToList()))
            .ToList();

        return Ok(result);
    }

    /// <summary>
    /// CREATE: Tworzy nowy projekt w bazie danych.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ProjectSummaryDto>> CreateProject(
        [FromBody] CreateProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();

        var codeExists = await dbContext.Projects
            .AsNoTracking()
            .AnyAsync(p => p.Code == normalizedCode, cancellationToken);

        if (codeExists)
        {
            return Conflict(new { Message = $"Projekt o kodzie '{normalizedCode}' ju¿ istnieje." });
        }

        var project = new Project
        {
            Code = normalizedCode,
            Name = request.Name.Trim(),
            Summary = request.Summary?.Trim(),
            TargetReleaseDate = request.TargetReleaseDate
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync(cancellationToken);

        var dto = new ProjectSummaryDto(
            project.Id,
            project.Code,
            project.Name,
            project.Summary,
            project.TargetReleaseDate,
            project.IsArchived,
            0);

        return CreatedAtAction(nameof(GetProjectBoard), new { id = project.Id }, dto);
    }

    /// <summary>
    /// CREATE: Dodaje nowe zadanie do wskazanego projektu.
    /// </summary>
    [HttpPost("{id:guid}/tasks")]
    public async Task<ActionResult<TaskItemDto>> CreateTask(
        Guid id,
        [FromBody] CreateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var projectExists = await dbContext.Projects
            .AnyAsync(p => p.Id == id, cancellationToken);

        if (!projectExists)
        {
            return NotFound(new { Message = $"Nie znaleziono projektu o identyfikatorze {id}." });
        }

        var nextRef = await dbContext.Tasks
            .Where(t => t.ProjectId == id)
            .Select(t => (int?)t.ReferenceNumber)
            .MaxAsync(cancellationToken) ?? 100;

        var task = new TaskItem
        {
            ReferenceNumber = nextRef + 1,
            Title = request.Title.Trim(),
            AcceptanceCriteria = request.AcceptanceCriteria?.Trim(),
            Priority = request.Priority,
            AssigneeHandle = request.AssigneeHandle?.Trim(),
            EstimatedHours = request.EstimatedHours,
            ProjectId = id
        };

        dbContext.Tasks.Add(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        var dto = new TaskItemDto(
            task.Id,
            task.ReferenceNumber,
            task.Title,
            task.AcceptanceCriteria,
            task.Stage,
            task.Priority,
            task.AssigneeHandle,
            task.EstimatedHours,
            []);

        return CreatedAtAction(nameof(GetProjectBoard), new { id }, dto);
    }

    /// <summary>
    /// UPDATE: Aktualizuje dane i status istniej¹cego zadania.
    /// </summary>
    [HttpPut("tasks/{taskId:guid}")]
    public async Task<ActionResult<TaskItemDto>> UpdateTask(
        Guid taskId,
        [FromBody] UpdateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var task = await dbContext.Tasks
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

        if (task is null)
        {
            return NotFound(new { Message = $"Nie znaleziono zadania o identyfikatorze {taskId}." });
        }

        task.Title = request.Title.Trim();
        task.AcceptanceCriteria = request.AcceptanceCriteria?.Trim();
        task.Stage = request.Stage;
        task.Priority = request.Priority;
        task.AssigneeHandle = request.AssigneeHandle?.Trim();
        task.EstimatedHours = request.EstimatedHours;

        await dbContext.SaveChangesAsync(cancellationToken);

        var dto = new TaskItemDto(
            task.Id,
            task.ReferenceNumber,
            task.Title,
            task.AcceptanceCriteria,
            task.Stage,
            task.Priority,
            task.AssigneeHandle,
            task.EstimatedHours,
            task.Comments
                .Select(c => new CommentDto(
                    c.Id,
                    c.Body,
                    c.AuthorHandle,
                    c.IsInternalNote,
                    c.PostedAtUtc,
                    c.EditedAtUtc))
                .ToList());

        return Ok(dto);
    }

    /// <summary>
    /// DELETE: Usuwa zadanie (oraz kaskadowo jego komentarze) z bazy danych.
    /// </summary>
    [HttpDelete("tasks/{taskId:guid}")]
    public async Task<IActionResult> DeleteTask(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var task = await dbContext.Tasks
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

        if (task is null)
        {
            return NotFound(new { Message = $"Nie znaleziono zadania o identyfikatorze {taskId}." });
        }

        dbContext.Tasks.Remove(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// DELETE: Usuwa projekt wraz z powi¹zanymi zadaniami i komentarzami.
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteProject(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var project = await dbContext.Projects
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (project is null)
        {
            return NotFound(new { Message = $"Nie znaleziono projektu o identyfikatorze {id}." });
        }

        dbContext.Projects.Remove(project);
        await dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}