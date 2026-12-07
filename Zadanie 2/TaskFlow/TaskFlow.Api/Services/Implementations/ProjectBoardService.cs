using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Data;
using TaskFlow.Api.Domain.Entities;
using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Services.Abstractions;
using TaskFlow.Api.Services.Results;

namespace TaskFlow.Api.Services.Implementations;

public sealed class ProjectBoardService(TaskFlowDbContext dbContext) : IProjectBoardService
{
    public async Task<IReadOnlyList<ProjectSummaryDto>> GetProjectsAsync(
        bool includeArchived,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Projects.AsNoTracking();

        if (!includeArchived)
        {
            query = query.Where(p => !p.IsArchived);
        }

        return await query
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
    }

    public async Task<ServiceResult<ProjectBoardDto>> GetProjectBoardAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var project = await dbContext.Projects
            .AsNoTracking()
            .Include(p => p.Tasks)
                .ThenInclude(t => t.Comments)
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project is null)
        {
            return ServiceResult<ProjectBoardDto>.NotFound(
                $"Nie znaleziono projektu o identyfikatorze {projectId}.");
        }

        var tasks = project.Tasks
            .OrderBy(t => t.Stage)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.ReferenceNumber)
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

        var board = new ProjectBoardDto(
            project.Id,
            project.Code,
            project.Name,
            project.Summary,
            project.TargetReleaseDate,
            project.IsArchived,
            tasks);

        return ServiceResult<ProjectBoardDto>.Ok(board);
    }

    public async Task<ServiceResult<ProjectBoardDto>> CreateProjectAsync(
        CreateProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalizedCode) || string.IsNullOrWhiteSpace(request.Name))
        {
            return ServiceResult<ProjectBoardDto>.Validation("Kod oraz nazwa projektu są wymagane.");
        }

        var codeExists = await dbContext.Projects
            .AsNoTracking()
            .AnyAsync(p => p.Code == normalizedCode, cancellationToken);

        if (codeExists)
        {
            return ServiceResult<ProjectBoardDto>.Conflict(
                $"Projekt o kodzie '{normalizedCode}' już istnieje.");
        }

        var project = new Project
        {
            Id = Guid.NewGuid(),
            Code = normalizedCode,
            Name = request.Name.Trim(),
            Summary = string.IsNullOrWhiteSpace(request.Summary) ? null : request.Summary.Trim(),
            TargetReleaseDate = request.TargetReleaseDate,
            IsArchived = false,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync(cancellationToken);

        var dto = new ProjectBoardDto(
            project.Id,
            project.Code,
            project.Name,
            project.Summary,
            project.TargetReleaseDate,
            project.IsArchived,
            []);

        return ServiceResult<ProjectBoardDto>.Ok(dto);
    }

    public async Task<ServiceResult> DeleteProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var project = await dbContext.Projects
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project is null)
        {
            return ServiceResult.NotFound($"Nie znaleziono projektu o identyfikatorze {projectId}.");
        }

        // Reguła biznesowa: ochrona projektów z zadaniami w aktywnej realizacji lub przeglądzie kodu
        var hasActiveTasks = project.Tasks.Any(t =>
            t.Stage is WorkStage.InProgress or WorkStage.CodeReview);

        if (hasActiveTasks)
        {
            return ServiceResult.Conflict(
                "Nie można usunąć projektu, który zawiera zadania w trakcie realizacji lub przeglądu kodu.");
        }

        dbContext.Projects.Remove(project);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult.Ok();
    }
}