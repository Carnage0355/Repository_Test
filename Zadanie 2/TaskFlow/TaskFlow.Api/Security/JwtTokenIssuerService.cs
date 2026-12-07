using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TaskFlow.Api.DTOs;

namespace TaskFlow.Api.Security;

public sealed class JwtTokenIssuerService(IOptions<JwtOptions> options) : ITokenIssuerService
{
    private sealed record EngineerProfile(
        string SubjectId,
        string Handle,
        string Role,
        string ClearanceLevel,
        string Squad);

    private static readonly IReadOnlyDictionary<string, EngineerProfile> Profiles =
        new Dictionary<string, EngineerProfile>(StringComparer.OrdinalIgnoreCase)
        {
            ["@patryk"] = new("eng-121", "@patryk", "LeadArchitect", "L3", "CorePlatform"),
            ["@anna"] = new("eng-131", "@anna", "SprintContributor", "L2", "WebExperience"),
            ["@marek"] = new("eng-141", "@marek", "StakeholderViewer", "L1", "ProductOps")
        };

    private readonly JwtOptions _options = options.Value;

    public TokenResponse? IssueToken(IssueTokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(_options.DemoAccessCode) ||
            !string.Equals(request.AccessCode, _options.DemoAccessCode, StringComparison.Ordinal))
        {
            return null;
        }

        var normalizedHandle = request.Handle.Trim();
        if (!Profiles.TryGetValue(normalizedHandle, out var profile))
        {
            return null;
        }

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, profile.SubjectId),
            new(ClaimTypes.NameIdentifier, profile.SubjectId),
            new(ClaimTypes.Name, profile.Handle),
            new(ClaimTypes.Role, profile.Role),
            new("clearance_level", profile.ClearanceLevel),
            new("squad", profile.Squad),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddMinutes(_options.ExpirationMinutes);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        var serializedToken = new JwtSecurityTokenHandler().WriteToken(token);

        return new TokenResponse(
            AccessToken: serializedToken,
            TokenType: "Bearer",
            ExpiresInSeconds: _options.ExpirationMinutes * 60,
            Handle: profile.Handle,
            Role: profile.Role,
            ClearanceLevel: profile.ClearanceLevel,
            Squad: profile.Squad);
    }
}