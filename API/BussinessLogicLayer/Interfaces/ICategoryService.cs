using CashCanvas.Core.Beans;
using CashCanvas.Core.DTOs;

namespace CashCanvas.Services.Interfaces;

public interface ICategoryService
{
    Task<ResponseResult<bool>> AddCategoryAsync(CategoryDTO category);
        Task<List<CategoryDTO>> GetCategoryListAsync(Guid userId);
        Task<CategoryDTO?> GetCategoryByIdAsync(Guid categoryId, Guid userId);
        Task<ResponseResult<bool>> UpdateCategoryAsync(CategoryDTO category);
        Task<ResponseResult<bool>> DeleteCategoryAsync(Guid categoryId, Guid userId);
    
}
