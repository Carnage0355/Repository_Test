namespace TaskFlow.Api.Domain.Entities;

public class Comment
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public required string Body { get; set; }

    public required string AuthorHandle { get; set; }

    /// <summary>
    /// Odró¿nia wewnêtrzn¹ notatkê zespo³u od komentarza widocznego dla klienta.
    /// </summary>
    public bool IsInternalNote { get; set; }

    public DateTimeOffset PostedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Nullable: pozostaje null do momentu pierwszej edycji komentarza.
    /// </summary>
    public DateTimeOffset? EditedAtUtc { get; set; }

    // Klucz obcy i w³aœciwoœæ nawigacyjna (N:1 -> TaskItem)
    public Guid TaskItemId { get; set; }
    public TaskItem TaskItem { get; set; } = null!;
}