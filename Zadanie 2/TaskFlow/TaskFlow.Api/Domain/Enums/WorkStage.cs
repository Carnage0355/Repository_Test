namespace TaskFlow.Api.Domain.Enums;

public enum WorkStage
{
    Backlog = 0,
    InProgress = 1,
    CodeReview = 2,
    Blocked = 3,
    Completed = 4
}