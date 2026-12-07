using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.DTOs;

/// Żądanie wydania tokenu JWT dla konta inżynierskiego.
public record IssueTokenRequest(
    [Required, MaxLength(80)] string Handle,
    [Required, MaxLength(100)] string AccessCode
);

/// Odpowiedź zawierająca wygenerowany token dostępu JWT oraz profil uprawnień.
public record TokenResponse(
    string AccessToken,
    string TokenType,
    int ExpiresInSeconds,
    string Handle,
    string Role,
    string ClearanceLevel,
    string Squad
);

/// Informacje o uwierzytelnionym użytkowniku odczytane z roszczeń (claims) tokenu JWT.
public record CurrentPrincipalDto(
    string SubjectId,
    string Handle,
    string Role,
    string ClearanceLevel,
    string Squad,
    IReadOnlyDictionary<string, string> Claims
);