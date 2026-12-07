using TaskFlow.Api.Domain.Enums;

namespace TaskFlow.Api.Domain.Entities;

public class TaskItem
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    /// Numer porz¹dkowy zadania w obrêbie projektu (np. 101).
    /// </summary>
    public int ReferenceNumber { get; set; }

    public required string Title { get; set; }

    /// <summary>
    /// Nullable: drobne poprawki techniczne nie wymagaj¹ formalnych kryteriów akceptacji.
    /// </summary>
    public string? AcceptanceCriteria { get; set; }

    public WorkStage Stage { get; set; } = WorkStage.Backlog;

    public TaskPriority Priority { get; set; } = TaskPriority.Normal;

    /// <summary>
    /// Nullable: zadanie w backlogu mo¿e nie mieæ jeszcze przypisanego programisty.
    /// </summary>
    public string? AssigneeHandle { get; set; }

    /// <summary>
    /// Nullable: estymacja pojawia siê dopiero po planowaniu sprintu.
    /// </summary>
    public decimal? EstimatedHours { get; set; }

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    // Klucz obcy i w³aœciwoœæ nawigacyjna (N:1 -> Project)
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    // Relacja 1:N -> jedno zadanie ma wiele komentarzy
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}