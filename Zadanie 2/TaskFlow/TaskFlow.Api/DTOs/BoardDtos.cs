using TaskFlow.Api.Domain.Enums;

namespace TaskFlow.Api.DTOs;

public record CommentDto(
    Guid Id,
    string AuthorHandle,
    string Body,
    bool IsInternalNote,
    DateTimeOffset PostedAtUtc,
    bool IsEdited);

public record TaskItemDto(
    Guid Id,
    string Code,
    string Title,
    WorkStage Stage,
    TaskPriority Priority,
    string? AssigneeHandle,
    decimal? EstimatedHours,
    IReadOnlyList<CommentDto> Comments);

public record ProjectBoardDto(
    Guid Id,
    string Code,
    string Name,
    string? Summary,
    DateOnly? TargetReleaseDate,
    int TotalTasks,
    IReadOnlyList<TaskItemDto> Tasks);

public record CreateTaskItemRequest(
    string Title,
    string? AcceptanceCriteria,
    TaskPriority Priority,
    string? AssigneeHandle,
    decimal? EstimatedHours);