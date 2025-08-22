using System.Net;
using System.Net.Mail;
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
    
    public async Task<ResponseResult<LoginResponseDTO>> AuthenticateUserAsync(LoginRequestDTO loginRequest, string fingerprint)
        {
            try
            {
                ResponseResult<LoginResponseDTO> result = new();
                UserDTO? user = await FetchUserAsync(_unitOfWork, loginRequest.Email);

                if (user == null)
                {
                    result.Message = Messages.WARNING_EMAIL_NOT_FOUND;
                        result.Status = ResponseStatus.NotFound;
                        return result;
                }

                if (!BCrypt.Net.BCrypt.Verify(loginRequest.Password, user.HashPassword))
                {
                    result.Message = Messages.ERROR_PASSWORD_MISMATCH;
                            result.Status = ResponseStatus.Error;
                    return result;
                }

                PopulateLoginResult(result, user, loginRequest, fingerprint, _jwtService);

                // await UpdateLastLoginAsync(user.UserId);

                return result;
            }
            catch (Exception)
            {
                throw;
            }
        }

    // public async Task<ResponseResult<LoginResponseDTO>> AuthenticateUserAsync(LoginRequestDTO loginRequest, string fingerprint)
    // {
    //     try
    //     {
    //         ResponseResult<LoginResponseDTO> result = new();
    //         UserDTO? user = await _unitOfWork.Users.GetFirstOrDefaultAsync(
    //                             u => u.Email.ToLower() == loginRequest.Email.ToLower() && u.IsActive,
    //                             u => new UserDTO
    //                             {
    //                                 UserId = u.UserId,
    //                                 UserEmail = u.Email,
    //                                 UserName = u.UserName,
    //                                 HashPassword = u.HashPassword,
    //                                 CreatedAt = u.CreatedAt
    //                             }
    //                         );
    //         if (user == null)
    //         {
    //             result.Message = Messages.WARNING_EMAIL_NOT_FOUND;
    //             result.Status = ResponseStatus.NotFound;
    //             return result;
    //         }
    //         else
    //         {
    //             if (BCrypt.Net.BCrypt.Verify(loginRequest.Password, user.HashPassword))
    //             {
    //                 TimeSpan refreshTokenExpiry = loginRequest.IsRememberMe ? TimeSpan.FromDays(30) : TimeSpan.FromHours(6);
    //                 string createdAt = user.CreatedAt.ToString("dd MMM''yy");

    //                 TokenGenerationRequestDTO accessTokenDto = new()
    //                 {
    //                     UserId = user.UserId,
    //                     Email = user.UserEmail,
    //                     Purpose = "Login Access",
    //                     Expiry = TimeSpan.FromMinutes(15),
    //                     Fingerprint = fingerprint,
    //                     AdditionalClaims = new Dictionary<string, string>
    //                         {
    //                             { "UserName", user.UserName },
    //                             { "AccountCreatedOn", createdAt }
    //                         }
    //                 };

    //                 TokenGenerationRequestDTO refreshTokenDTO = new()
    //                 {
    //                     UserId = user.UserId,
    //                     Email = user.UserEmail,
    //                     Purpose = "Refresh Token",
    //                     Expiry = refreshTokenExpiry,
    //                     Fingerprint = fingerprint,
    //                 };

    //                 result.Data = new()
    //                 {
    //                     AccessToken = _jwtService.GenerateJwtToken(accessTokenDto),
    //                     RefreshToken = _jwtService.GenerateJwtToken(refreshTokenDTO),
    //                     AccessTokenExpiry = DateTime.Now.AddMinutes(15),
    //                     RefreshTokenExpiry = loginRequest.IsRememberMe ? DateTime.Now.AddDays(30) : DateTime.Now.AddHours(6),
    //                     UserId = user.UserId.ToString(),
    //                     UserName = user.UserName,
    //                     Email = user.UserEmail
    //                 };
    //                 result.Message = Messages.SUCCESS_LOGIN;
    //                 result.Status = ResponseStatus.Success;
    //                 await UpdateLastLoginAsync(user.UserId);
    //             }
    //             else
    //             {
    //                 result.Message = Messages.ERROR_PASSWORD_MISMATCH;
    //                 result.Status = ResponseStatus.Error;
    //             }
    //         }
    //         return result;
    //     }
    //     catch (Exception)
    //     {
    //         throw;
    //     }
    // }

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
            CreatedAt = DateTime.UtcNow,
            ModifiedAt = DateTime.UtcNow
        };

        // Save user
        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.CompleteAsync();

        // Send verification email (async fire-and-forget)
        _ = Task.Run(() => SendVerificationEmail(user));

        return ResponseResult<bool>.Success(Messages.SUCCESS_SIGNUP, true);
    }

    // Helper methods below

    private static void PopulateLoginResult(ResponseResult<LoginResponseDTO> result, UserDTO user,
                                                        LoginRequestDTO loginRequest, string fingerprint, IJWTService jwtService)
    {
        TimeSpan refreshTokenExpiry = loginRequest.IsRememberMe ? TimeSpan.FromDays(30) : TimeSpan.FromHours(6);
        string createdAt = user.CreatedAt.ToString("dd MMM''yy");

        TokenGenerationRequestDTO accessTokenDto = BuildAccessTokenDto(user, fingerprint, createdAt);
        TokenGenerationRequestDTO refreshTokenDto = BuildRefreshTokenDto(user, fingerprint, refreshTokenExpiry);

        result.Data = new LoginResponseDTO
        {
            AccessToken = jwtService.GenerateJwtToken(accessTokenDto),
            RefreshToken = jwtService.GenerateJwtToken(refreshTokenDto),
            AccessTokenExpiry = DateTime.Now.AddMinutes(15),
            RefreshTokenExpiry = loginRequest.IsRememberMe ? DateTime.Now.AddDays(30) : DateTime.Now.AddHours(6),
            UserDetails = new()
            {
                UserId = user.UserId.ToString(),
                UserName = user.UserName,
                Email = user.UserEmail,
                AccountCreatedOn = createdAt
            }
        };
        result.Message = Messages.SUCCESS_LOGIN;
        result.Status = ResponseStatus.Success;
    }

    private static TokenGenerationRequestDTO BuildAccessTokenDto(UserDTO user, string fingerprint, string createdAt)
    {
        return new TokenGenerationRequestDTO
        {
            UserId = user.UserId,
            Email = user.UserEmail,
            Purpose = "Login Access",
            Expiry = TimeSpan.FromMinutes(15),
            Fingerprint = fingerprint,
            AdditionalClaims = new Dictionary<string, string>
            {
                { "UserName", user.UserName },
                { "AccountCreatedOn", createdAt }
            }
        };
    }

    private static TokenGenerationRequestDTO BuildRefreshTokenDto(UserDTO user, string fingerprint, TimeSpan expiry)
    {
        return new TokenGenerationRequestDTO
        {
            UserId = user.UserId,
            Email = user.UserEmail,
            Purpose = "Refresh Token",
            Expiry = expiry,
            Fingerprint = fingerprint
        };
    }

    private static async Task<UserDTO?> FetchUserAsync(IUnitOfWork unitOfWork, string email)
    {
        return await unitOfWork.Users.GetFirstOrDefaultAsync(
            u => u.Email.ToLower() == email.ToLower() && u.IsActive,
            u => new UserDTO
            {
                UserId = u.UserId,
                UserEmail = u.Email,
                UserName = u.UserName,
                HashPassword = u.HashPassword,
                CreatedAt = u.CreatedAt
            }
        );
    }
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
        string token = _jwtService.GenerateJwtToken(tokenDto);
        if (string.IsNullOrEmpty(token))
        {
            return false; // Token generation failed
        }

        string resetLink = $"{_configuration["AppBaseUrl"]}/Authentication/ResetPassword?token={token}";
        string emailBody = await GetEmailBodyAsync(Constants.FORGOT_PASSWORD_FILE);
        emailBody = emailBody.Replace("{{reset_link}}", resetLink);
        string subject = Constants.EMAIL_SUBJECT_FORGOT_PASSWORD;
        return await SendEmailAsync(user.UserEmail, subject, emailBody);
    }
        public static async Task<string> GetEmailBodyAsync(string templateName)
    {
        string templatePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Templates", templateName);
        return await File.ReadAllTextAsync(templatePath);
    }
    public async Task<bool> SendEmailAsync(string emailId, string subject, string emailBody)
    {
        try
        {
            MailMessage mail = new()
            {
                From = new MailAddress(_emailSettings.SenderEmail),
                Subject = subject,
                Body = emailBody,
                IsBodyHtml = true
            };

            SmtpClient client = new(_emailSettings.SmtpServer)
            {
                Port = _emailSettings.SmtpPort,
                Credentials = new NetworkCredential(_emailSettings.SenderEmail, _emailSettings.SenderPassword),
                EnableSsl = true,
                UseDefaultCredentials = false
            };

            mail.To.Add(emailId);
            await client.SendMailAsync(mail);

            return true; // Email sent successfully
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Email sending failed: {ex.Message}");
            return false; // Email failed to send
        }
    }

    private async Task UpdateLastLoginAsync(Guid userId)
    {
        User? userEntity = await _unitOfWork.Users.GetByIdAsync(userId);
        if (userEntity != null)
        {
            userEntity.LastLoginAt = DateTime.UtcNow;
            userEntity.ModifiedAt = DateTime.UtcNow;
            _unitOfWork.Users.Update(userEntity);
            await _unitOfWork.CompleteAsync();
        }
    }

}
