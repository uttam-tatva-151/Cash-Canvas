using CashCanvas.Common.ConstantHandler;
using CashCanvas.Core.Beans;
using CashCanvas.Core.Beans.Configuration;
using CashCanvas.Core.Beans.Enums;
using CashCanvas.Core.DTOs;
using CashCanvas.Core.Entities;
using CashCanvas.Data.UnitOfWork;
using CashCanvas.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace CashCanvas.Services.Services;

public class AuthenticationService(IJWTService jwtService, IOptions<EmailSettings> emailSettings,
                                     IConfiguration configuration,
                                     IUnitOfWork unitOfWork) : IAuthenticationService
{
    private readonly IJWTService _jwtService = jwtService;
    private readonly EmailSettings _emailSettings = emailSettings.Value;
    private readonly IConfiguration _configuration = configuration;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    public async Task<ResponseResult<LoginResponseDTO>> AuthenticateUserAsync(LoginRequestDTO loginRequest)
    {
        try
        {
            ResponseResult<LoginResponseDTO> result = new();
            UserDTO? user = await _unitOfWork.Users.GetFirstOrDefaultAsync(
                                u => u.Email.ToLower() == loginRequest.Email.ToLower() && u.IsActive,
                                u => new UserDTO
                                {
                                    UserId = u.UserId,
                                    UserEmail = u.Email,
                                    UserName = u.UserName,
                                    HashPassword = u.HashPassword,
                                    CreatedAt = u.CreatedAt
                                }
                            );
            if (user == null)
            {
                result.Message = Messages.WARNING_EMAIL_NOT_FOUND;
                result.Status = ResponseStatus.NotFound;
                return result;
            }
            else
            {
                if (BCrypt.Net.BCrypt.Verify(loginRequest.Password, user.HashPassword))
                {
                    string createdAt = user.CreatedAt.ToString("dd MMM''yy");
                    TokenGenerationRequestDTO tokenDto = new ()
                        {
                            UserId = user.UserId,
                            Email = user.UserEmail,
                            Purpose = "Login Access",
                            Expiry = TimeSpan.FromMinutes(15), 
                            AdditionalClaims = new Dictionary<string, string>
                            {
                                { "UserName", user.UserName },
                                { "AccountCreatedOn", createdAt }
                            }
                        };

                    user.AccessToken = _jwtService.GenerateJwtToken(tokenDto);
                    result.Data = new ()
                    {
                        AccessToken = user.AccessToken,
                        UserId = user.UserId.ToString(),
                        UserName = user.UserName,
                        Email = user.UserEmail
                    };
                    result.Message = Messages.SUCCESS_LOGIN;
                    result.Status = ResponseStatus.Success;
                    await UpdateLastLoginAsync(user.UserId);
                }
                else
                {
                    result.Message = Messages.ERROR_PASSWORD_MISMATCH;
                    result.Status = ResponseStatus.Error;
                }
            }
            return result;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<ResponseResult<bool>> RegisterUserAsync(NewUserDTO registerRequest)
    {
        // Null check
        if (registerRequest == null)
            return ResponseResult<bool>.Fail(Messages.BAD_REQUEST, false, [Messages.WARNING_NULL_REQUEST]);

        // Email and Username normalization
        string normalizedEmail = registerRequest.EmailId.Trim().ToLowerInvariant();
        string normalizedUserName = registerRequest.UserName.Trim();
        if (string.IsNullOrWhiteSpace(normalizedEmail) || string.IsNullOrWhiteSpace(normalizedUserName))
            return ResponseResult<bool>.Fail(Messages.BAD_REQUEST, false, [Messages.WARNING_INVALID_INPUT]);

        // Uniqueness checks

        bool IsUniqueUser = await _unitOfWork.Users.GetFirstOrDefaultAsync(u => u.UserName == normalizedUserName && u.Email == normalizedEmail) != null;
        if (IsUniqueUser)
            return ResponseResult<bool>.Fail(
                    MessageHelper.GetWarningMessage(WarningOperationType.AlreadyExists, Constants.USER),
                    false,
                    [MessageHelper.GetWarningMessage(WarningOperationType.AlreadyExists, Constants.USER)]
                    );

        // Create user entity
        User user = new()
        {
            Email = normalizedEmail,
            UserName = normalizedUserName,
            HashPassword = BCrypt.Net.BCrypt.HashPassword(registerRequest.Password),
            IsActive = true, 
            CreatedAt = DateTime.Now,
            ModifiedAt = DateTime.Now
        };

        // Save user
        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.CompleteAsync();

        // Send verification email (async fire-and-forget)
        _ = Task.Run(() => SendVerificationEmail(user));

        return ResponseResult<bool>.Success(Messages.SUCCESS_SIGNUP, true);
    }

    // Helper methods below

    private static void SendVerificationEmail(User user)
    {
        // Generate verification token and send email
        // Implementation depends on your email and token system
    }

    public Task<ResponseResult<bool>> ResetPassword(UpdatePasswordDTO updatePassword)
    {
        throw new NotImplementedException();
    }

     public async Task<ResponseResult<bool>> SendForgotPassLink(string EmailId)
    {
        ResponseResult<bool> result = new();
        try
        {
            UserDTO? user = await _unitOfWork.Users.GetFirstOrDefaultAsync(
                                u => u.Email.ToLower() == EmailId.ToLower() && u.IsActive,
                                u => new UserDTO
                                {
                                    UserId = u.UserId,
                                    UserEmail = u.Email,
                                    UserName = u.UserName,
                                    HashPassword = u.HashPassword,
                                    CreatedAt = u.CreatedAt
                                }
                            );
            if (user == null)
            {
                result.Message = Messages.WARNING_EMAIL_NOT_FOUND;
                result.Status = ResponseStatus.NotFound;
                return result;
            }
            else
            {
                if (await HelperToSend(user))
                {
                    result.Message = Messages.SUCCESS_FORGOT_PASSWORD;
                    result.Status = ResponseStatus.Success;
                }
                else
                {
                    result.Message = Messages.ERROR_FORGOT_PASSWORD;
                    result.Status = ResponseStatus.Error;
                }
            }
        }
        catch (Exception ex)
        {
            result.Message = ex.Message;
            result.Status = ResponseStatus.Error;
        }
        return result;
    }

    private async Task<bool> HelperToSend(UserDTO user)
    {
        TokenGenerationRequestDTO tokenDto = new()
        {
            UserId = user.UserId,
            Email = user.UserEmail,
            Purpose = "Reset Password",
            Expiry = TimeSpan.FromHours(6),
            AdditionalClaims = new Dictionary<string, string>
            {
                { "userName", user.UserName },
                
            }
        };
        string token = await _jwtService.GenerateJwtToken(tokenDto);
        if (string.IsNullOrEmpty(token))
        {
            return false; // Token generation failed
        }

        string resetLink = $"{_configuration["AppBaseUrl"]}/Authentication/ResetPassword?token={token}";
        string emailBody = await GetEmailBodyAsync(Constants.FORGOT_PASSWORD_FILE);
        emailBody = emailBody.Replace("{{reset_link}}", resetLink);
        string subject = Constants.EMAIL_SUBJECT_FORGOT_PASSWORD;
        return await SendEmailAsync(emailId, subject, emailBody);
    }

    private async Task UpdateLastLoginAsync(Guid userId)
    {
        User? userEntity = await _unitOfWork.Users.GetByIdAsync(userId);
        if (userEntity != null)
        {
            userEntity.LastLoginAt = DateTime.Now;
            _unitOfWork.Users.Update(userEntity);
            await _unitOfWork.CompleteAsync();
        }
    }

}
