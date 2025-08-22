using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CashCanvas.Common.ConstantHandler;
using CashCanvas.Core.Beans.Configuration;
using CashCanvas.Core.Beans.Enums;
using CashCanvas.Core.DTOs;
using CashCanvas.Data.UnitOfWork;
using CashCanvas.Services.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CashCanvas.Services.Services;

/// <summary>
/// Service for generating and validating JWT access and refresh tokens, 
/// extracting claims principals, and handling token renewal.
/// </summary>
public class JWTService(IOptions<JwtConfig> jwtConfig, IUnitOfWork unitOfWork) : IJWTService
{
    private readonly JwtConfig _jwtConfig = jwtConfig.Value;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Generates a secure JWT for any purpose (access, refresh, reset, etc.).
    /// </summary>
    public string GenerateJwtToken(TokenGenerationRequestDTO tokenMetaData)
    {
        ArgumentNullException.ThrowIfNull(tokenMetaData);
        if (tokenMetaData.Expiry <= TimeSpan.Zero) throw new ArgumentException("Expiry must be positive.");
        if (string.IsNullOrEmpty(tokenMetaData.Purpose)) throw new ArgumentException("Purpose claim is required.");

        if (string.IsNullOrWhiteSpace(_jwtConfig.Key))
            throw new InvalidOperationException(MessageHelper.GetErrorMessage(OperationType.NotFound, Constants.JWT_KEY));
        if (_jwtConfig.EncryptingCredentialsKey == null || _jwtConfig.EncryptingCredentialsKey.Length == 0)
            throw new InvalidOperationException(Constants.JWE_KEY_NOT_SET);

        // Signing key and credentials
        SymmetricSecurityKey securityKey = new(Encoding.UTF8.GetBytes(_jwtConfig.Key));
        SigningCredentials signingCredentials = new(securityKey, SecurityAlgorithms.HmacSha256);

        // Encrypting key and credentials (for JWE)
        byte[] keyBytes = Convert.FromBase64String(_jwtConfig.EncryptingCredentialsKey);
        if (keyBytes.Length != 32)
            throw new InvalidOperationException("EncryptingCredentialsKey must be a base64-encoded 32-byte (256-bit) key.");
        SymmetricSecurityKey encryptKey = new SymmetricSecurityKey(keyBytes);
        EncryptingCredentials encryptingCredentials = new(
            encryptKey,
            SecurityAlgorithms.Aes256KW,
            SecurityAlgorithms.Aes128CbcHmacSha256
        );

        // Claims
        List<Claim> claims =
        [
            new Claim(JwtRegisteredClaimNames.Sub, tokenMetaData.UserId.ToString()),
        new Claim(JwtRegisteredClaimNames.Email, tokenMetaData.Email ?? ""),
        new Claim("purpose", tokenMetaData.Purpose),
        new Claim("Fingerprint", tokenMetaData.Fingerprint),
        new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        ];

        // Add additional custom claims, avoiding reserved ones
        if (tokenMetaData.AdditionalClaims != null)
        {
            foreach (KeyValuePair<string, string> pair in tokenMetaData.AdditionalClaims)
            {
                if (pair.Key != JwtRegisteredClaimNames.Sub &&
                    pair.Key != JwtRegisteredClaimNames.Email &&
                    pair.Key != "purpose" &&
                    pair.Key != JwtRegisteredClaimNames.Iat &&
                    pair.Key != JwtRegisteredClaimNames.Jti &&
                    pair.Key != "Fingerprint")
                {
                    claims.Add(new Claim(pair.Key, pair.Value));
                }
            }
        }

        DateTime notBefore = tokenMetaData.NotBefore ?? DateTime.UtcNow;

        // Compose the token descriptor for JWE (encrypted JWT)
        SecurityTokenDescriptor tokenDescriptor = new()
        {
            Subject = new ClaimsIdentity(claims),
            NotBefore = notBefore,
            Expires = notBefore.Add(tokenMetaData.Expiry),
            Issuer = tokenMetaData.Issuer ?? _jwtConfig.Issuer,
            Audience = tokenMetaData.Audience ?? _jwtConfig.Audience,
            SigningCredentials = signingCredentials,
            EncryptingCredentials = encryptingCredentials // <--- This is the key change for encrypted claims!
        };

        JwtSecurityTokenHandler handler = new();

        SecurityToken token;
        try
        {
            token = handler.CreateToken(tokenDescriptor);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to generate JWT token.", ex);
        }

        return handler.WriteToken(token);
    }

    /// <summary>
    /// Generates a JWT access token for the specified user.
    /// </summary>
    /// <param name="user">The user data transfer object.</param>
    /// <returns>The generated JWT access token as a string.</returns>
    public string GenerateAccessToken(UserDTO user)
    {
        if (string.IsNullOrWhiteSpace(_jwtConfig.Key))
            throw new InvalidOperationException(MessageHelper.GetErrorMessage(OperationType.NotFound, Constants.JWT_KEY));

        SymmetricSecurityKey securityKey = new(Encoding.UTF8.GetBytes(_jwtConfig.Key ?? string.Empty));
        SigningCredentials credentials = new(securityKey, SecurityAlgorithms.HmacSha256);

        string createdAt = user.CreatedAt.ToString("dd MMM''yy");
        Claim[] claims =
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.UserName.Trim()),
                new Claim(ClaimTypes.Email, user.UserEmail.Trim()),
                new Claim("AccountCreatedOn", createdAt),

                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ];

        JwtSecurityToken tokenDescriptor = new(
            _jwtConfig.Issuer,
            _jwtConfig.Audience,
            claims,
            notBefore: DateTime.Now,
            expires: DateTime.Now.AddMinutes(15),
            signingCredentials: credentials
        );

        string token;
        try
        {
            token = new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to generate JWT token.", ex);
        }

        return token;
    }

    /// <summary>
    /// Generates a JWT refresh token for the specified user and device.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="deviceId">The device identifier.</param>
    /// <param name="expiryDays">The number of days before expiry.</param>
    /// <returns>The generated JWT refresh token as a string.</returns>
    public string GenerateRefreshToken(Guid userId, string deviceId, int expiryDays = 7)
    {
        if (string.IsNullOrWhiteSpace(_jwtConfig.Key))
            throw new InvalidOperationException(MessageHelper.GetErrorMessage(OperationType.NotFound, Constants.JWT_KEY));

        SymmetricSecurityKey securityKey = new(Encoding.UTF8.GetBytes(_jwtConfig.Key ?? string.Empty));
        SigningCredentials credentials = new(securityKey, SecurityAlgorithms.HmacSha256);

        Claim[] claims =
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim("DeviceId", deviceId.Trim()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            ];

        JwtSecurityToken tokenDescriptor = new(
            _jwtConfig.Issuer,
            _jwtConfig.Audience,
            claims,
            notBefore: DateTime.Now,
            expires: DateTime.Now.AddDays(expiryDays),
            signingCredentials: credentials
        );

        string token;
        try
        {
            token = new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to generate JWT token.", ex);
        }

        return token;
    }

    /// <summary>
    /// Validates the specified JWT token using the configured security parameters,
    /// optionally enforcing expiration and not-before checks based on <paramref name="validateLifetime"/>.
    /// Returns the <see cref="ClaimsPrincipal"/> if the token is valid; otherwise, returns null.
    /// </summary>
    /// <param name="token">The JWT token string to validate and parse.</param>
    /// <param name="validateLifetime">
    /// If true, validates the token's lifetime (expiration and not-before); 
    /// if false, ignores token lifetime validation (useful for reading expired tokens).
    /// </param>
    /// <returns>The validated <see cref="ClaimsPrincipal"/> if valid; otherwise, null.</returns>
    public ClaimsPrincipal? GetPrincipalFromToken(string token, bool validateLifetime)
    {
        JwtSecurityTokenHandler tokenHandler = new();
        byte[] key = Encoding.UTF8.GetBytes(_jwtConfig.Key);

        TokenValidationParameters validationParameters = new()
        {
            ValidateIssuer = true,
            ValidIssuer = _jwtConfig.Issuer,
            ValidateAudience = true,
            ValidAudience = _jwtConfig.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ValidateLifetime = validateLifetime, // For refresh token you may want to allow expired tokens if rotating
            ClockSkew = TimeSpan.Zero
        };

        try
        {
            ClaimsPrincipal principal = tokenHandler.ValidateToken(token, validationParameters, out _);
            return principal;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Validates a refresh token and generates a new access token if valid.
    /// </summary>
    /// <param name="refreshToken">The refresh token to validate.</param>
    /// <returns>A new JWT access token as a string if the refresh token is valid.</returns>
    /// <exception cref="ArgumentException">Thrown if the refresh token is null or empty.</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown if the refresh token is invalid or the user is not found.</exception>
    /// <exception cref="InvalidOperationException">Thrown if access token generation fails.</exception>
    public async Task<string> ValidateRefreshTokenAndGenerateAccessTokenAsync(string refreshToken, string fingerprint)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new ArgumentException("Refresh token cannot be null or empty.", nameof(refreshToken));

        // Validate refresh token and extract user id (and device id, if needed)
        ClaimsPrincipal principal = GetPrincipalFromToken(refreshToken, validateLifetime: true)
                                    ?? throw new UnauthorizedAccessException("Invalid refresh token.");

        // Extract user id from claims

        Claim? userIdClaim = (principal.FindFirst(JwtRegisteredClaimNames.Sub)
                                    ?? principal.FindFirst(ClaimTypes.NameIdentifier))
                                    ?? throw new UnauthorizedAccessException("Refresh token does not contain a valid user id.");

        if (!Guid.TryParse(userIdClaim.Value, out Guid userId))
            throw new UnauthorizedAccessException("Refresh token contains invalid user id format.");

        // Retrieve user info from database (implement your own User repository/service)
        UserDTO? user = await _unitOfWork.Users.GetFirstOrDefaultAsync(
                                                    u => u.UserId == userId && u.IsActive,
                                                    u => new UserDTO
                                                    {
                                                        UserId = u.UserId,
                                                        UserEmail = u.Email,
                                                        UserName = u.UserName,
                                                        HashPassword = u.HashPassword,
                                                        CreatedAt = u.CreatedAt
                                                    }
                                                )
                                    ?? throw new UnauthorizedAccessException("User not found.");

        // Generate new access token

        string accessToken = GenerateAccessToken(user);
        if (string.IsNullOrWhiteSpace(accessToken))
            throw new InvalidOperationException("Failed to generate access token.");
        return accessToken;
    }

    /// <summary>
    /// Validates the given refresh token by checking its signature, issuer, audience, and expiration.
    /// Returns true if the token is valid and not expired; otherwise, false.
    /// </summary>
    /// <param name="refreshToken">The JWT refresh token to validate.</param>
    /// <returns>True if the refresh token is valid; otherwise, false.</returns>
    public Task<bool> ValidateRefreshTokenAsync(string refreshToken, string fingerprint)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return Task.FromResult(false);

        // Uses your existing helper; validates lifetime/signature/issuer/audience
        ClaimsPrincipal? principal = GetPrincipalFromToken(refreshToken, validateLifetime: true);

        // Returns true if valid, false otherwise
        return Task.FromResult(principal != null);
    }
}