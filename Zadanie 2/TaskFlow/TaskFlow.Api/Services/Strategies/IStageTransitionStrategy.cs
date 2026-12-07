using TaskFlow.Api.Domain.Enums;

namespace TaskFlow.Api.Services.Strategies;

/// Strategia weryfikująca reguły biznesowe wymagane przy przejściu zadania na wskazany etap tablicy.

public interface IStageTransitionStrategy
{
    bool AppliesTo(WorkStage targetStage);

    string? ValidateTransition(
        WorkStage targetStage,
        string? assigneeHandle,
        string? acceptanceCriteria,
        decimal? estimatedHours);
}