using TaskFlow.Api.Domain.Enums;

namespace TaskFlow.Api.Services.Strategies;

/// Wymusza przypisanie wykonawcy przed podjęciem lub zablokowaniem zadania.
public sealed class ActiveWorkStageStrategy : IStageTransitionStrategy
{
    public bool AppliesTo(WorkStage targetStage) =>
        targetStage is WorkStage.InProgress or WorkStage.Blocked;

    public string? ValidateTransition(
        WorkStage targetStage,
        string? assigneeHandle,
        string? acceptanceCriteria,
        decimal? estimatedHours)
    {
        if (string.IsNullOrWhiteSpace(assigneeHandle))
        {
            return $"Zadanie w etapie '{targetStage}' musi mieć przypisanego wykonawcę (AssigneeHandle).";
        }

        return null;
    }
}