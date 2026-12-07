using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Domain.Entities;
using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Services.Abstractions;
using TaskFlow.Api.Services.Results;
using TaskFlow.Api.Services.Strategies;

namespace TaskFlow.Api.Services.Implementations;

public sealed class TaskWorkflowService(
    TaskFlowDbContext dbContext,
    IEnumerable<IStageTransitionStrategy> transitionStrategies) : ITaskWorkflowService
{
    public async Task<IReadOnlyList<TaskDetailsDto>> GetAllTasksAsync(
        WorkStage? stage,
        TaskPriority? priority,
        Guid? projectId,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Tasks
            .AsNoTracking()
            .Include(t => t.Project)
            .Include(t => t.Comments)
            .AsQueryable();

        if (stage.HasValue)
        {
            query = query.Where(t => t.Stage == stage.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority.Value);
        }

        if (projectId.HasValue)
        {
            query = query.Where(t => t.ProjectId == projectId.Value);
        }

        var tasks = await query
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.Project.Code)
            .ThenBy(t => t.ReferenceNumber)
            .ToListAsync(cancellationToken);

        return tasks.Select(MapToDetailsDto).ToList();
    }

    public async Task<ServiceResult<TaskDetailsDto>> GetTaskByIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var task = await dbContext.Tasks
            .AsNoTracking()
            .Include(t => t.Project)
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

        if (task is null)
        {
            return ServiceResult<TaskDetailsDto>.NotFound(
                $"Nie znaleziono zadania o identyfikatorze {taskId}.");
        }

        return ServiceResult<TaskDetailsDto>.Ok(MapToDetailsDto(task));
    }

    public async Task<ServiceResult<TaskDetailsDto>> CreateStandaloneTaskAsync(
        CreateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.ProjectId == Guid.Empty)
        {
            return ServiceResult<TaskDetailsDto>.Validation("Identyfikator projektu jest wymagany.");
        }

        var createdEntityResult = await CreateTaskEntityAsync(
            request.ProjectId,
            request.Title,
            request.AcceptanceCriteria,
            request.Priority,
            request.AssigneeHandle,
            request.EstimatedHours,
            cancellationToken);

        if (!createdEntityResult.IsSuccess)
        {
            return new ServiceResult<TaskDetailsDto>(null, createdEntityResult.Error);
        }

        return ServiceResult<TaskDetailsDto>.Ok(MapToDetailsDto(createdEntityResult.Value!));
    }

    public async Task<ServiceResult<TaskDetailsDto>> UpdateTaskDetailsAsync(
        Guid taskId,
        UpdateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var updatedEntityResult = await UpdateTaskEntityAsync(taskId, request, cancellationToken);
        if (!updatedEntityResult.IsSuccess)
        {
            return new ServiceResult<TaskDetailsDto>(null, updatedEntityResult.Error);
        }

        return ServiceResult<TaskDetailsDto>.Ok(MapToDetailsDto(updatedEntityResult.Value!));
    }

    public async Task<ServiceResult<IReadOnlyList<TaskItemDto>>> GetTasksByStageAsync(
        Guid projectId,
        WorkStage? stage,
        CancellationToken cancellationToken = default)
    {
        var projectExists = await dbContext.Projects
            .AsNoTracking()
            .AnyAsync(p => p.Id == projectId, cancellationToken);

        if (!projectExists)
        {
            return ServiceResult<IReadOnlyList<TaskItemDto>>.NotFound(
                $"Nie znaleziono projektu o identyfikatorze {projectId}.");
        }

        var tasksQuery = dbContext.Tasks
            .AsNoTracking()
            .Include(t => t.Comments)
            .Where(t => t.ProjectId == projectId);

        if (stage.HasValue)
        {
            tasksQuery = tasksQuery.Where(t => t.Stage == stage.Value);
        }

        var tasks = await tasksQuery
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.ReferenceNumber)
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<TaskItemDto>>.Ok(tasks.Select(MapToDto).ToList());
    }

    public async Task<ServiceResult<TaskItemDto>> CreateTaskAsync(
        Guid projectId,
        CreateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var createdEntityResult = await CreateTaskEntityAsync(
            projectId,
            request.Title,
            request.AcceptanceCriteria,
            request.Priority,
            request.AssigneeHandle,
            request.EstimatedHours,
            cancellationToken);

        if (!createdEntityResult.IsSuccess)
        {
            return new ServiceResult<TaskItemDto>(null, createdEntityResult.Error);
        }

        return ServiceResult<TaskItemDto>.Ok(MapToDto(createdEntityResult.Value!));
    }

    public async Task<ServiceResult<TaskItemDto>> UpdateTaskAsync(
        Guid taskId,
        UpdateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var updatedEntityResult = await UpdateTaskEntityAsync(taskId, request, cancellationToken);
        if (!updatedEntityResult.IsSuccess)
        {
            return new ServiceResult<TaskItemDto>(null, updatedEntityResult.Error);
        }

        return ServiceResult<TaskItemDto>.Ok(MapToDto(updatedEntityResult.Value!));
    }

    public async Task<ServiceResult> DeleteTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var task = await dbContext.Tasks
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

        if (task is null)
        {
            return ServiceResult.NotFound($"Nie znaleziono zadania o identyfikatorze {taskId}.");
        }

        if (task.Project.IsArchived)
        {
            return ServiceResult.Conflict(
                $"Nie można usuwać zadań ze zarchiwizowanego projektu '{task.Project.Code}'.");
        }

        dbContext.Tasks.Remove(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult.Ok();
    }

    private async Task<ServiceResult<TaskItem>> CreateTaskEntityAsync(
        Guid projectId,
        string title,
        string? acceptanceCriteria,
        TaskPriority priority,
        string? assigneeHandle,
        decimal? estimatedHours,
        CancellationToken cancellationToken)
    {
        var project = await dbContext.Projects
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project is null)
        {
            return ServiceResult<TaskItem>.NotFound(
                $"Nie znaleziono projektu o identyfikatorze {projectId}.");
        }

        if (project.IsArchived)
        {
            return ServiceResult<TaskItem>.Conflict(
                $"Projekt '{project.Code}' jest zarchiwizowany i nie przyjmuje nowych zadań.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return ServiceResult<TaskItem>.Validation("Tytuł zadania jest wymagany.");
        }

        if (estimatedHours is < 0)
        {
            return ServiceResult<TaskItem>.Validation("Szacowany czas pracy nie może być ujemny.");
        }

        var maxReferenceNumber = await dbContext.Tasks
            .Where(t => t.ProjectId == projectId)
            .Select(t => (int?)t.ReferenceNumber)
            .MaxAsync(cancellationToken) ?? 100;

        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            ReferenceNumber = maxReferenceNumber + 1,
            Title = title.Trim(),
            AcceptanceCriteria = string.IsNullOrWhiteSpace(acceptanceCriteria)
                ? null
                : acceptanceCriteria.Trim(),
            Stage = WorkStage.Backlog,
            Priority = priority,
            AssigneeHandle = string.IsNullOrWhiteSpace(assigneeHandle)
                ? null
                : assigneeHandle.Trim(),
            EstimatedHours = estimatedHours,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ProjectId = projectId,
            Project = project
        };

        dbContext.Tasks.Add(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<TaskItem>.Ok(task);
    }

    private async Task<ServiceResult<TaskItem>> UpdateTaskEntityAsync(
        Guid taskId,
        UpdateTaskItemRequest request,
        CancellationToken cancellationToken)
    {
        var task = await dbContext.Tasks
            .Include(t => t.Project)
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

        if (task is null)
        {
            return ServiceResult<TaskItem>.NotFound(
                $"Nie znaleziono zadania o identyfikatorze {taskId}.");
        }

        if (task.Project.IsArchived)
        {
            return ServiceResult<TaskItem>.Conflict(
                $"Nie można edytować zadań w zarchiwizowanym projekcie '{task.Project.Code}'.");
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return ServiceResult<TaskItem>.Validation("Tytuł zadania jest wymagany.");
        }

        if (request.EstimatedHours is < 0)
        {
            return ServiceResult<TaskItem>.Validation("Szacowany czas pracy nie może być ujemny.");
        }

        var transitionError = transitionStrategies
            .Where(s => s.AppliesTo(request.Stage))
            .Select(s => s.ValidateTransition(
                request.Stage,
                request.AssigneeHandle,
                request.AcceptanceCriteria,
                request.EstimatedHours))
            .FirstOrDefault(error => error is not null);

        if (transitionError is not null)
        {
            return ServiceResult<TaskItem>.Validation(transitionError);
        }

        task.Title = request.Title.Trim();
        task.AcceptanceCriteria = string.IsNullOrWhiteSpace(request.AcceptanceCriteria)
            ? null
            : request.AcceptanceCriteria.Trim();
        task.Stage = request.Stage;
        task.Priority = request.Priority;
        task.AssigneeHandle = string.IsNullOrWhiteSpace(request.AssigneeHandle)
            ? null
            : request.AssigneeHandle.Trim();
        task.EstimatedHours = request.EstimatedHours;

        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<TaskItem>.Ok(task);
    }

    private static TaskItemDto MapToDto(TaskItem task) =>
        new(
            task.Id,
            task.ReferenceNumber,
            task.Title,
            task.AcceptanceCriteria,
            task.Stage,
            task.Priority,
            task.AssigneeHandle,
            task.EstimatedHours,
            MapComments(task.Comments));

    private static TaskDetailsDto MapToDetailsDto(TaskItem task) =>
        new(
            task.Id,
            task.ReferenceNumber,
            task.Title,
            task.AcceptanceCriteria,
            task.Stage,
            task.Priority,
            task.AssigneeHandle,
            task.EstimatedHours,
            task.CreatedAtUtc,
            task.ProjectId,
            task.Project.Code,
            task.Project.Name,
            MapComments(task.Comments));

    private static IReadOnlyList<CommentDto> MapComments(IEnumerable<Comment> comments) =>
        comments
            .OrderBy(c => c.PostedAtUtc)
            .Select(c => new CommentDto(
                c.Id,
                c.Body,
                c.AuthorHandle,
                c.IsInternalNote,
                c.PostedAtUtc,
                c.EditedAtUtc))
            .ToList();
}