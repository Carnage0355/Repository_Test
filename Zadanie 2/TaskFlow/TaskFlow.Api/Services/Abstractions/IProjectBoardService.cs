using TaskFlow.Api.DTOs;
using TaskFlow.Api.Services.Results;

namespace TaskFlow.Api.Services.Abstractions;

public interface IProjectBoardService
{
    Task<IReadOnlyList<ProjectSummaryDto>> GetProjectsAsync(
        bool includeArchived,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ProjectBoardDto>> GetProjectBoardAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ProjectBoardDto>> CreateProjectAsync(
        CreateProjectRequest request,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);
}