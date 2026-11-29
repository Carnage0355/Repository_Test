using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Domain.Entities;
using TaskFlow.Api.Domain.Enums;
using TaskFlow.Api.DTOs;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    [HttpGet("sample-board")]
    public ActionResult<ProjectBoardDto> GetSampleBoard()
    {
        var project = BuildSampleProject();
        var dto = MapToBoardDto(project);
        return Ok(dto);
    }

    private static Project BuildSampleProject()
    {
        var project = new Project
        {
            Code = "TF-CORE",
            Name = "TaskFlow Core Platform",
            Summary = "Szkielet systemu zarz¹dzania zadaniami in¿ynierskimi.",
            TargetReleaseDate = new DateOnly(2026, 12, 15)
        };

        var task = new TaskItem
        {
            ReferenceNumber = 101,
            Title = "Zaprojektowaæ model domenowy pod EF Core",
            AcceptanceCriteria = "Encje Project, TaskItem i Comment z relacjami 1:N.",
            Stage = WorkStage.InProgress,
            Priority = TaskPriority.High,
            AssigneeHandle = "@dev.lead",
            EstimatedHours = 4.5m,
            ProjectId = project.Id,
            Project = project
        };

        var comment = new Comment
        {
            AuthorHandle = "@architect",
            Body = "Pamiêtaj o odseparowaniu rekordów DTO od encji domenowych.",
            IsInternalNote = true,
            TaskItemId = task.Id,
            TaskItem = task
        };

        task.Comments.Add(comment);
        project.Tasks.Add(task);

        return project;
    }

    private static ProjectBoardDto MapToBoardDto(Project project) =>
        new(
            project.Id,
            project.Code,
            project.Name,
            project.Summary,
            project.TargetReleaseDate,
            project.Tasks.Count,
            project.Tasks.Select(t => new TaskItemDto(
                t.Id,
                $"{project.Code}-{t.ReferenceNumber}",
                t.Title,
                t.Stage,
                t.Priority,
                t.AssigneeHandle,
                t.EstimatedHours,
                t.Comments.Select(c => new CommentDto(
                    c.Id,
                    c.AuthorHandle,
                    c.Body,
                    c.IsInternalNote,
                    c.PostedAtUtc,
                    c.EditedAtUtc.HasValue
                )).ToList()
            )).ToList()
        );
}