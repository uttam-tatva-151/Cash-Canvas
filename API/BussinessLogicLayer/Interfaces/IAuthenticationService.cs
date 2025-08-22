using CashCanvas.Core.Beans;
using CashCanvas.Core.DTOs;

namespace CashCanvas.Services.Interfaces;

public interface IAuthenticationService
{
    Task<ResponseResult<LoginResponseDTO>> AuthenticateUserAsync(LoginRequestDTO loginRequest, string fingerprint);
    Task<ResponseResult<bool>> RegisterUserAsync(NewUserDTO registerRequest);
    Task<ResponseResult<bool>> ResetPassword(UpdatePasswordDTO updatePassword);

    Task<ResponseResult<bool>> SendForgotPassLink(string email);
    // Task<ResponseResult<LoginResponseDTO>> AuthenticateUserAsync(LoginRequestDTO request);
}
