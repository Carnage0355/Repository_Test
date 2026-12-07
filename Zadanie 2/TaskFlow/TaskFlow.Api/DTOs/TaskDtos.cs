using System.ComponentModel.DataAnnotations;
using TaskFlow.Api.Domain.Enums;

namespace TaskFlow.Api.DTOs;

public record CreateTaskRequest(
    [Required] Guid ProjectId,
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? AcceptanceCriteria,
    TaskPriority Priority = TaskPriority.Normal,
    [MaxLength(80)] string? AssigneeHandle = null,
    decimal? EstimatedHours = null
);

public record TaskDetailsDto(
    Guid Id,
    int ReferenceNumber,
    string Title,
    string? AcceptanceCriteria,
    WorkStage Stage,
    TaskPriority Priority,
    string? AssigneeHandle,
    decimal? EstimatedHours,
    DateTimeOffset CreatedAtUtc,
    Guid ProjectId,
    string ProjectCode,
    string ProjectName,
    IReadOnlyList<CommentDto> Comments
);