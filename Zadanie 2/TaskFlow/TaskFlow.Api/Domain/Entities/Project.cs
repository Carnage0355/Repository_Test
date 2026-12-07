namespace TaskFlow.Api.Domain.Entities;

public class Project
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    /// Unikalny kod biznesowy projektu, np. "TF-CORE".
    /// </summary>
    public required string Code { get; set; }

    public required string Name { get; set; }

    /// <summary>
    /// Nullable: projekty wewnêtrzne mog¹ powstaæ bez rozbudowanego opisu.
    /// </summary>
    public string? Summary { get; set; }

    /// <summary>
    /// Nullable: projekty ci¹g³e nie maj¹ sztywnej daty wdro¿enia.
    /// </summary>
    public DateOnly? TargetReleaseDate { get; set; }

    public bool IsArchived { get; set; }

    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    // Relacja 1:N -> jeden projekt zawiera wiele zadañ
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}