using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Services.Results;

namespace TaskFlow.Api.Services.Abstractions;

public interface ITaskWorkflowService
{
    Task<ServiceResult<IReadOnlyList<TaskItemDto>>> GetTasksByStageAsync(
        Guid projectId,
        WorkStage? stage,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<TaskItemDto>> CreateTaskAsync(
        Guid projectId,
        CreateTaskItemRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<TaskItemDto>> UpdateTaskAsync(
        Guid taskId,
        UpdateTaskItemRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);
}