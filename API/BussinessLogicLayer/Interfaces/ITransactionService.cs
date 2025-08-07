
using CashCanvas.Core.Beans;
using CashCanvas.Core.DTOs;

namespace CashCanvas.Services.Interfaces;

public interface ITransactionService
{
    Task<ResponseResult<List<CategoryDTO>>> AddTransactionAsync(TransactionDTO newTransaction);
    Task<ResponseResult<bool>> DeleteTransactionAsync(Guid id);
    Task<byte[]> ExportTransactionsToCsv(Guid userId);

    Task<byte[]> ExportTransactionsToExcel(Guid userId);

    Task<List<CategoryDTO>> GetCategoryListAsync(Guid userId);
    Task<TransactionDTO> GetTransactionByIdAsync(Guid id);
    Task<List<TransactionDTO>> GetTransactionListAsync(Guid userId);
    Task<ResponseResult<bool>> UpdateTransactionAsync(TransactionDTO transaction);
}
