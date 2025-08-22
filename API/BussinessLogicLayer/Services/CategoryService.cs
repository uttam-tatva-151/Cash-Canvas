using CashCanvas.Common.ConstantHandler;
using CashCanvas.Core.Beans;
using CashCanvas.Core.Beans.Enums;
using CashCanvas.Core.DTOs;
using CashCanvas.Core.Entities;
using CashCanvas.Data.Models;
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
                    Message = MessageHelper.GetSuccessMessage(OperationType.Add, Constants.CATEGORY),
                    Status = ResponseStatus.Success,
                    Data = true
                };
            }
            else
            {
                return new ResponseResult<bool>()
                {
                    Message = MessageHelper.GetErrorMessage(OperationType.Add, Constants.CATEGORY),
                    Status = ResponseStatus.Error,
                    Data = false
                };
            }
        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Add, Constants.CATEGORY), ex);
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
                Type = Enum.TryParse<CategoryDTO.CategoryType>(c.Type, true, out CategoryDTO.CategoryType type) ? type : default,
                UserId = c.UserId
            })];
            return result;
        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.CATEGORY), ex);
        }
    }

    public async Task<ResponseResult<bool>> UpdateCategoryAsync(CategoryDTO category)
    {
        if (category == null || category.CategoryId == Guid.Empty)
        {
            return new ResponseResult<bool>
            {
                Message = Messages.WARNING_INVALID_INPUT,
                Status = ResponseStatus.Warning
            };
        }

        try
        {
            Category? existing = await _unitOfWork.Categories.GetByIdAsync(category.CategoryId);
            if (existing == null || !existing.IsActive)
            {
                return new ResponseResult<bool>
                {
                    Message = MessageHelper.GetErrorMessage(OperationType.NotFound, Constants.CATEGORY),
                    Status = ResponseStatus.Error
                };
            }

            if (await _unitOfWork.Categories.ExistsAsync(c =>
                c.CategoryName.ToLower() == category.CategoryName.ToLower() &&
                c.UserId == category.UserId &&
                c.CategoryId != category.CategoryId &&
                c.IsActive))
            {
                return new ResponseResult<bool>
                {
                    Message = MessageHelper.GetWarningMessage(WarningOperationType.AlreadyExists, Constants.CATEGORY),
                    Status = ResponseStatus.Warning
                };
            }

            existing.CategoryName = category.CategoryName;
            existing.Description = category.Description;
            existing.Type = category.Type.ToString();
            existing.ModifiedAt = DateTime.UtcNow;

            _unitOfWork.Categories.Update(existing);
            int result = await _unitOfWork.CompleteAsync();

            return new ResponseResult<bool>
            {
                Message = result > 0
                    ? MessageHelper.GetSuccessMessage(OperationType.Update, Constants.CATEGORY)
                    : MessageHelper.GetErrorMessage(OperationType.Update, Constants.CATEGORY),
                Status = result > 0 ? ResponseStatus.Success : ResponseStatus.Error,
                Data = result > 0
            };
        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Update, Constants.CATEGORY), ex);
        }
    }

    public async Task<ResponseResult<bool>> DeleteCategoryAsync(Guid categoryId, Guid userId)
    {
        if (categoryId == Guid.Empty)
        {
            return new ResponseResult<bool>
            {
                Message = Messages.WARNING_INVALID_INPUT,
                Status = ResponseStatus.Warning
            };
        }

        try
        {
            Category? category = await _unitOfWork.Categories.GetByIdAsync(categoryId);
            if (category == null || !category.IsActive || category.UserId != userId)
            {
                return new ResponseResult<bool>
                {
                    Message = MessageHelper.GetErrorMessage(OperationType.NotFound, Constants.CATEGORY),
                    Status = ResponseStatus.Error
                };
            }

            category.IsActive = false;
            category.ModifiedAt = DateTime.UtcNow;

            _unitOfWork.Categories.Update(category);
            int result = await _unitOfWork.CompleteAsync();

            return new ResponseResult<bool>
            {
                Message = result > 0
                    ? MessageHelper.GetSuccessMessage(OperationType.Delete, Constants.CATEGORY)
                    : MessageHelper.GetErrorMessage(OperationType.Delete, Constants.CATEGORY),
                Status = result > 0 ? ResponseStatus.Success : ResponseStatus.Error,
                Data = result > 0
            };
        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Delete, Constants.CATEGORY), ex);
        }
    }

    public async Task<CategoryDTO?> GetCategoryByIdAsync(Guid categoryId, Guid userId)
    {
        try
        {
            Category? category = await _unitOfWork.Categories.GetByIdAsync(categoryId);
            if (category == null || !category.IsActive || category.UserId != userId)
                return null;

            return new CategoryDTO
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName,
                Description = category.Description,
                Type = Enum.TryParse<CategoryDTO.CategoryType>(category.Type, true, out CategoryDTO.CategoryType type) ? type : default,
                UserId = category.UserId
            };
        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.CATEGORY), ex);
        }
    }
}
