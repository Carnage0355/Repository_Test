using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.DTOs;
using TaskFlow.Api.Security;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(ITokenIssuerService tokenIssuerService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("token")]
    [EndpointSummary("Wydanie tokenu JWT")]
    [EndpointDescription("Wystawia podpisany token JWT dla jednego z kont zespołowych (@patryk, @anna, @marek) po podaniu lokalnego kodu dostępu.")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<TokenResponse> IssueToken([FromBody] IssueTokenRequest request)
    {
        var tokenResponse = tokenIssuerService.IssueToken(request);
        if (tokenResponse is null)
        {
            return Unauthorized(new { message = "Nieprawidłowy identyfikator użytkownika lub kod dostępu." });
        }

        return Ok(tokenResponse);
    }

    [Authorize]
    [HttpGet("me")]
    [EndpointSummary("Profil i roszczenia zalogowanego użytkownika")]
    [EndpointDescription("Zwraca dane identyfikacyjne oraz listę aktywnych claims odczytanych z tokenu JWT.")]
    [ProducesResponseType(typeof(CurrentPrincipalDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<CurrentPrincipalDto> GetCurrentPrincipal()
    {
        var claimsMap = User.Claims
            .GroupBy(c => c.Type)
            .ToDictionary(g => g.Key, g => string.Join(", ", g.Select(c => c.Value)));

        var dto = new CurrentPrincipalDto(
            SubjectId: User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown",
            Handle: User.Identity?.Name ?? "unknown",
            Role: User.FindFirstValue(ClaimTypes.Role) ?? "none",
            ClearanceLevel: User.FindFirstValue("clearance_level") ?? "none",
            Squad: User.FindFirstValue("squad") ?? "none",
            Claims: claimsMap);

        return Ok(dto);
    }
}