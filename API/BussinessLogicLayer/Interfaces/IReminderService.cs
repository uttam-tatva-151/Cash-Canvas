using CashCanvas.Core.Beans;
using System;
using System.Threading.Tasks;

namespace CashCanvas.Services.Interfaces
{
    public interface IReminderService
    {
        Task<ResponseResult<bool>> SetReminderAsync(Guid billId, int days, Guid userId);
        Task<ResponseResult<bool>> UpdateRemindersForBillAsync(Guid billId, int daysDelta);
        Task<ResponseResult<bool>> DeleteRemindersForBillAsync(Guid billId);
    }
}