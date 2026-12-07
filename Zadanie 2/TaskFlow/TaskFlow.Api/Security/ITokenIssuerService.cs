using TaskFlow.Api.DTOs;

namespace TaskFlow.Api.Security;

public interface ITokenIssuerService
{
    TokenResponse? IssueToken(IssueTokenRequest request);
}