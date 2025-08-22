using CashCanvas.Core.Beans;
using CashCanvas.Core.DTOs;

namespace CashCanvas.Services.Interfaces;

public interface IBudgetService
{
    Task<List<BudgetDTO>> GetBudgetListAsync(Guid userId);
    Task<List<CategoryDTO>> GetCategoryListAsync(Guid userId);
    Task<ResponseResult<List<CategoryDTO>>> AddBudgetAsync(BudgetDTO newBudget);
    Task<BudgetDTO> GetBudgetByIdAsync(Guid budgetId);
    Task<ResponseResult<bool>> UpdateBudgetAsync(BudgetDTO budget);
    Task<ResponseResult<bool>> DeleteBudgetAsync(Guid budgetId);
}
