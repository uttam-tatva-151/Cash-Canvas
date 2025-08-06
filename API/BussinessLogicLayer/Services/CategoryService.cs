using CashCanvas.Common.ConstantHandler;
using CashCanvas.Core.Beans;
using CashCanvas.Core.Beans.Enums;
using CashCanvas.Core.DTOs;
using CashCanvas.Core.Entities;
using CashCanvas.Data.UnitOfWork;
using CashCanvas.Services.Interfaces;

namespace CashCanvas.Services.Services;

public class CategoryService(IUnitOfWork unitOfWork) : ICategoryService
{

    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<ResponseResult<bool>> AddCategoryAsync(CategoryDTO category)
    {
        if (category is null)
        {
            return new ResponseResult<bool>()
            {
                Message = Messages.WARNING_INVALID_CREDENTIALS,
                Status = ResponseStatus.Warning
            };
        }
        try
        {
            if (await _unitOfWork.Categories.ExistsAsync(c => c.CategoryName.ToLower() == category.CategoryName.ToLower() && 
                                                                c.UserId == category.UserId && 
                                                                c.IsActive))
            {
                return new ResponseResult<bool>()
                {
                    Message = MessageHelper.GetWarningMessage(WarningOperationType.AlreadyExists, Constants.CATEGORY),
                    Status = ResponseStatus.Warning
                };
            }
            Category newCategory = new()
            {
                CategoryName = category.CategoryName,
                Description = category.Description,
                Type = category.Type.ToString(),
                UserId = category.UserId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            };
            await _unitOfWork.Categories.AddAsync(newCategory);
            int result = await _unitOfWork.CompleteAsync();

            if (result > 0)
            {
                return new ResponseResult<bool>()
                {
                    Message = MessageHelper.GetSuccessMessage(OperationType.Read,Constants.CATEGORY),
                    Status = ResponseStatus.Success,
                    Data = true
                };
            }
            else
            {
                return new ResponseResult<bool>()
                {
                    Message = MessageHelper.GetErrorMessage(OperationType.Add,Constants.CATEGORY),
                    Status = ResponseStatus.Error,
                    Data =  false
                };
            }
        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Add,Constants.CATEGORY), ex);
        }
    }

    public async Task<List<CategoryDTO>> GetCategoryListAsync(Guid userId)
    {
        try
        {
            IEnumerable<Category> categories = await _unitOfWork.Categories.GetListAsync(
                                                                    t => t.IsActive && t.UserId == userId);
            List<CategoryDTO> result = [.. categories.Select(c => new CategoryDTO()
            {
                CategoryId = c.CategoryId,
                CategoryName = c.CategoryName,
                Description = c.Description,
                Type = Enum.TryParse<CategoryDTO.CategoryType>(c.Type, true, out var type) ? type : default,
                UserId = c.UserId
            })];
            return result;
        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.TRANSACTION_LIST), ex);
        }
    }


}
