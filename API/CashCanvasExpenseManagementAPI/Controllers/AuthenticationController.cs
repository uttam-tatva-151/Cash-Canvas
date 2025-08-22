using CashCanvas.Common.ConstantHandler;
using CashCanvas.Core.Beans;
using CashCanvas.Core.Beans.Enums;
using CashCanvas.Core.DTOs;
using CashCanvas.Services.Interfaces;
using CashCanvas.WebApi.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CashCanvas.WebApi.Controllers;

// [TypeFilter(typeof(AesProtectionAttribute))]

[ApiController]
[Route("api/[controller]")]
public class AuthenticationController(IAuthenticationService authenticationService, IJWTService jwtService) : ControllerBase
{
    private readonly IAuthenticationService _authenticationService = authenticationService;
    private readonly IJWTService _jwtService = jwtService;

    [AllowAnonymous]
    // [TypeFilter(typeof(AesProtectionAttribute))]
    [HttpPost("login")]
    public async Task<IActionResult> LoginUser([FromBody] LoginRequestDTO request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new ResponseResult<UserDTO>
            {
                Status = ResponseStatus.Error,
                Message = MessageHelper.GetWarningMessage(WarningOperationType.InvalidInput, Constants.LOGIN_REQUEST),
                Errors = [.. ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)]
            });
        }
        string fingerprint = Request.Headers["X-Device-Fingerprint"].FirstOrDefault() ?? string.Empty;
        ResponseResult<LoginResponseDTO> result = await _authenticationService.AuthenticateUserAsync(request, fingerprint);

        return Ok(result);
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> RegisterUser([FromBody] NewUserDTO request)
    {
        // Validate model state if using data annotations
        if (!ModelState.IsValid)
        {
            return BadRequest(new ResponseResult<bool>
            {
                Status = ResponseStatus.Error,
                Message = MessageHelper.GetWarningMessage(WarningOperationType.InvalidInput, Constants.REGISTER_REQUEST),
                Errors = [.. ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)]
            });
        }

        ResponseResult<bool> result = await _authenticationService.RegisterUserAsync(request);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpPost("reset-password-link")]
    public async Task<IActionResult> ResetPasswordLink([FromBody] string email)
    {
        // Validate model state if using data annotations
        if (string.IsNullOrEmpty(email))
        {
            return BadRequest(new ResponseResult<bool>
            {
                Status = ResponseStatus.Error,
                Message = MessageHelper.GetWarningMessage(WarningOperationType.InvalidInput, Constants.RESET_PASSWORD_LINK_REQUEST),
                Errors = [.. ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)]
            });
        }

        ResponseResult<bool> result = await _authenticationService.SendForgotPassLink(email);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpPost("update-password")]
    public async Task<IActionResult> UpdatePassword([FromBody] UpdatePasswordDTO request)
    {
        // Validate model state if using data annotations
        if (!ModelState.IsValid)
        {
            return BadRequest(new ResponseResult<bool>
            {
                Status = ResponseStatus.Error,
                Message = MessageHelper.GetWarningMessage(WarningOperationType.InvalidInput, Constants.UPDATE_PASSWORD_REQUEST),
                Errors = [.. ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)]
            });
        }

        ResponseResult<bool> result = await _authenticationService.ResetPassword(request);
        return Ok(result);
    }

    // [AllowAnonymous]
    // [HttpPost("validate-and-refresh-token")]
    // public async Task<IActionResult> VerifyRefreshToken()
    // {
    //     ResponseResult<bool> result = await _jwtService.ValidateRefreshTokenAsync();
    //     return Ok(result);
    // }

    [Authorize]
    [HttpPost("logout")]
    public IActionResult Logout()
    {    
        // Clear cookies
        Response.Cookies.Delete("AccessToken");
        Response.Cookies.Delete("RefreshToken");
        
        return Ok(new ResponseResult<object>
        {
            Status = ResponseStatus.Success,
            Message = "Logged out successfully",
            Data = null
        });
    }
}
