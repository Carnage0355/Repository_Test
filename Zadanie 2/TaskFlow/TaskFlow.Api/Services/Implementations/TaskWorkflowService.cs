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

        var dtos = tasks
            .Select(MapToDto)
            .ToList();

        return ServiceResult<IReadOnlyList<TaskItemDto>>.Ok(dtos);
    }

    public async Task<ServiceResult<TaskItemDto>> CreateTaskAsync(
        Guid projectId,
        CreateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var project = await dbContext.Projects
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project is null)
        {
            return ServiceResult<TaskItemDto>.NotFound(
                $"Nie znaleziono projektu o identyfikatorze {projectId}.");
        }

        // Reguła biznesowa: zarchiwizowany projekt jest tylko do odczytu
        if (project.IsArchived)
        {
            return ServiceResult<TaskItemDto>.Conflict(
                $"Projekt '{project.Code}' jest zarchiwizowany i nie przyjmuje nowych zadań.");
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return ServiceResult<TaskItemDto>.Validation("Tytuł zadania jest wymagany.");
        }

        if (request.EstimatedHours is < 0)
        {
            return ServiceResult<TaskItemDto>.Validation("Szacowany czas pracy nie może być ujemny.");
        }

        var maxReferenceNumber = await dbContext.Tasks
            .Where(t => t.ProjectId == projectId)
            .Select(t => (int?)t.ReferenceNumber)
            .MaxAsync(cancellationToken) ?? 100;

        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            ReferenceNumber = maxReferenceNumber + 1,
            Title = request.Title.Trim(),
            AcceptanceCriteria = string.IsNullOrWhiteSpace(request.AcceptanceCriteria)
                ? null
                : request.AcceptanceCriteria.Trim(),
            Stage = WorkStage.Backlog,
            Priority = request.Priority,
            AssigneeHandle = string.IsNullOrWhiteSpace(request.AssigneeHandle)
                ? null
                : request.AssigneeHandle.Trim(),
            EstimatedHours = request.EstimatedHours,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ProjectId = projectId
        };

        dbContext.Tasks.Add(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<TaskItemDto>.Ok(MapToDto(task));
    }

    public async Task<ServiceResult<TaskItemDto>> UpdateTaskAsync(
        Guid taskId,
        UpdateTaskItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var task = await dbContext.Tasks
            .Include(t => t.Project)
            .Include(t => t.Comments)
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

        if (task is null)
        {
            return ServiceResult<TaskItemDto>.NotFound(
                $"Nie znaleziono zadania o identyfikatorze {taskId}.");
        }

        if (task.Project.IsArchived)
        {
            return ServiceResult<TaskItemDto>.Conflict(
                $"Nie można edytować zadań w zarchiwizowanym projekcie '{task.Project.Code}'.");
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return ServiceResult<TaskItemDto>.Validation("Tytuł zadania jest wymagany.");
        }

        // Delegacja reguł gotowości etapu do odpowiedniej strategii (Strategy Pattern)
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
            return ServiceResult<TaskItemDto>.Validation(transitionError);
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

        return ServiceResult<TaskItemDto>.Ok(MapToDto(task));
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
            task.Comments
                .OrderBy(c => c.PostedAtUtc)
                .Select(c => new CommentDto(
                    c.Id,
                    c.Body,
                    c.AuthorHandle,
                    c.IsInternalNote,
                    c.PostedAtUtc,
                    c.EditedAtUtc))
                .ToList());
}