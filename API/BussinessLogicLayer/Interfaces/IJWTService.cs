using System.Security.Claims;
using CashCanvas.Core.DTOs;

namespace CashCanvas.Services.Interfaces;

public interface IJWTService
{
    string GenerateAccessToken(UserDTO user);
    string GenerateRefreshToken(Guid userId, string deviceId, int expiresIn);
    ClaimsPrincipal? GetPrincipalFromToken(string token, bool validateLifetime);
    Task<bool> ValidateRefreshTokenAsync(string refreshToken, string fingerprint);
    Task<string> ValidateRefreshTokenAndGenerateAccessTokenAsync(string refreshToken, string fingerprint);
    string GenerateJwtToken(TokenGenerationRequestDTO tokenMetaData);
}
