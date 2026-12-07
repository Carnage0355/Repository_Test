using TaskFlow.Api.Domain.Enums;

namespace TaskFlow.Api.Services.Strategies;

/// Wymusza spełnienie kryteriów gotowości (wykonawca, kryteria akceptacji, wycena) przed Code Review lub zamknięciem zadania.

public sealed class VerificationStageStrategy : IStageTransitionStrategy
{
    public bool AppliesTo(WorkStage targetStage) =>
        targetStage is WorkStage.CodeReview or WorkStage.Completed;

    public string? ValidateTransition(
        WorkStage targetStage,
        string? assigneeHandle,
        string? acceptanceCriteria,
        decimal? estimatedHours)
    {
        if (string.IsNullOrWhiteSpace(assigneeHandle))
        {
            return $"Przejście do etapu '{targetStage}' wymaga przypisanego wykonawcy.";
        }

        if (string.IsNullOrWhiteSpace(acceptanceCriteria))
        {
            return $"Przejście do etapu '{targetStage}' wymaga zdefiniowanych kryteriów akceptacji (Definition of Done).";
        }

        if (!estimatedHours.HasValue || estimatedHours.Value <= 0)
        {
            return $"Przejście do etapu '{targetStage}' wymaga dodatniej wyceny czasowej (EstimatedHours).";
        }

        return null;
    }
}