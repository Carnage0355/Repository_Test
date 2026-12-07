using System.ComponentModel.DataAnnotations;
using TaskFlow.Api.Domain.Enums;

namespace TaskFlow.Api.DTOs;

public record ProjectSummaryDto(
    Guid Id,
    string Code,
    string Name,
    string? Summary,
    DateOnly? TargetReleaseDate,
    bool IsArchived,
    int TasksCount
);

public record ProjectBoardDto(
    Guid Id,
    string Code,
    string Name,
    string? Summary,
    DateOnly? TargetReleaseDate,
    bool IsArchived,
    IReadOnlyList<TaskItemDto> Tasks
);

public record TaskItemDto(
    Guid Id,
    int ReferenceNumber,
    string Title,
    string? AcceptanceCriteria,
    WorkStage Stage,
    TaskPriority Priority,
    string? AssigneeHandle,
    decimal? EstimatedHours,
    IReadOnlyList<CommentDto> Comments
);

public record CommentDto(
    Guid Id,
    string Body,
    string AuthorHandle,
    bool IsInternalNote,
    DateTimeOffset PostedAtUtc,
    DateTimeOffset? EditedAtUtc
);

public record CreateProjectRequest(
    [Required, MaxLength(20)] string Code,
    [Required, MaxLength(150)] string Name,
    [MaxLength(1000)] string? Summary,
    DateOnly? TargetReleaseDate
);

public record CreateTaskItemRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? AcceptanceCriteria,
    TaskPriority Priority = TaskPriority.Normal,
    [MaxLength(80)] string? AssigneeHandle = null,
    decimal? EstimatedHours = null
);

public record UpdateTaskItemRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? AcceptanceCriteria,
    WorkStage Stage,
    TaskPriority Priority,
    [MaxLength(80)] string? AssigneeHandle,
    decimal? EstimatedHours
);