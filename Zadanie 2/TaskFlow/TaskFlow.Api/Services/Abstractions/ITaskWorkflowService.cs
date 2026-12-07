using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Services.Results;

namespace TaskFlow.Api.Services.Abstractions;

public interface ITaskWorkflowService
{
    Task<IReadOnlyList<TaskDetailsDto>> GetAllTasksAsync(
        WorkStage? stage,
        TaskPriority? priority,
        Guid? projectId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<TaskDetailsDto>> GetTaskByIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<TaskDetailsDto>> CreateStandaloneTaskAsync(
        CreateTaskRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<TaskDetailsDto>> UpdateTaskDetailsAsync(
        Guid taskId,
        UpdateTaskItemRequest request,
        CancellationToken cancellationToken = default);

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