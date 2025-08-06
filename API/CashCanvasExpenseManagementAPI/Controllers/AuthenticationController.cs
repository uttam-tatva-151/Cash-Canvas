using CashCanvas.Common.ConstantHandler;
using CashCanvas.Core.Beans;
using CashCanvas.Core.Beans.Enums;
using CashCanvas.Core.DTOs;
using CashCanvas.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CashCanvas.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthenticationController(IAuthenticationService authenticationService) : ControllerBase
{
    private readonly IAuthenticationService _authenticationService = authenticationService;

    
    [AllowAnonymous]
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
        ResponseResult<LoginResponseDTO> result = await _authenticationService.AuthenticateUserAsync(request);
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
            return BadRequest (new ResponseResult<bool>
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
}
