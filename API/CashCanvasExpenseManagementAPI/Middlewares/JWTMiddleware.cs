using System.Security.Claims;
using CashCanvas.Common.ConstantHandler;
using CashCanvas.Common.ExceptionHandler;
using CashCanvas.Core.Beans.Configuration;
using CashCanvas.Services.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CashCanvas.WebApi.Middlewares
{
    public class JWTMiddleware(RequestDelegate next, IOptions<JwtConfig> jwtConfig)
    {
        private readonly RequestDelegate _next = next;
        private readonly JwtConfig _jwtConfig = jwtConfig.Value;


        public async Task Invoke(HttpContext context)
        {
            try
            {
                IJWTService jwtService = context.RequestServices.GetRequiredService<IJWTService>();
                string token = context.Request.Headers["Authorization"].FirstOrDefault()?.Replace("Bearer ", "") ?? string.Empty;
                string refreshToken = context.Request.Headers["X-Refresh-Token"].FirstOrDefault() ?? string.Empty;
                string fingerprint = context.Request.Headers["X-Device-Fingerprint"].FirstOrDefault() ?? string.Empty;

                // Check for fingerprint (you can make it required for sensitive APIs)
                if (string.IsNullOrWhiteSpace(fingerprint))
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsJsonAsync(new
                    {
                        error = "MissingDeviceFingerprint",
                        message = "Device fingerprint header is required."
                    });
                    return;
                }

                if (!string.IsNullOrEmpty(token))
                {
                    ClaimsPrincipal principal = jwtService.GetPrincipalFromToken(token, true) ?? throw new SecurityTokenException(Constants.INVALID_ACCESS_TOKEN);
                    context.User = principal;
                }
                else if (!string.IsNullOrEmpty(refreshToken))
                {
                    bool isRefreshTokenValid = await jwtService.ValidateRefreshTokenAsync(refreshToken, fingerprint);
                    if (isRefreshTokenValid)
                    {
                        string newAccessToken = await jwtService.ValidateRefreshTokenAndGenerateAccessTokenAsync(refreshToken, fingerprint);

                        if (!string.IsNullOrEmpty(refreshToken) && !string.IsNullOrEmpty(newAccessToken))
                        {
                            ClaimsPrincipal principal = jwtService.GetPrincipalFromToken(newAccessToken, true) ?? throw new SecurityTokenException(Constants.INVALID_ACCESS_TOKEN);
                            if (principal != null)
                            {
                                context.User = principal;
                                context.Response.Headers.Authorization = $"Bearer {newAccessToken}";
                            }
                        }
                    }
                    else
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        await context.Response.WriteAsJsonAsync(new
                        {
                            error = Constants.INVALID_ACCESS_TOKEN,
                            message = "Refresh token is invalid or expired."
                        });
                        return;
                    }
                }

            }
            catch (Exception ex)
            {
                context.Response.StatusCode = ex is SecurityTokenException ? StatusCodes.Status401Unauthorized : StatusCodes.Status500InternalServerError;

                await context.Response.WriteAsJsonAsync(new
                {
                    error = ex is SecurityTokenException ? Constants.INVALID_ACCESS_TOKEN : "Internal Server Error",
                    message = ex.Message
                });
                return;
            }

            await _next(context);
        }

    }
    public static class ClaimsPrincipalExtensions
    {
        public static Guid GetUserId(this ClaimsPrincipal user)
        {
            ArgumentNullException.ThrowIfNull(user);
            Claim? userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?? user.FindFirst("sub");
            return userIdClaim != null && Guid.TryParse(userIdClaim.Value, out Guid userId) ? userId : Guid.Empty;
        }
        public static string GetUserName(this ClaimsPrincipal user)
        {
            ArgumentNullException.ThrowIfNull(user);
            Claim? userNameClaim = user.FindFirst(ClaimTypes.Name);
            return userNameClaim?.Value ?? string.Empty;
        }
    }
}
