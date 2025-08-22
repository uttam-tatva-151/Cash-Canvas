using CashCanvas.Core.Beans;
using CashCanvas.Core.Beans.Enums;
using CashCanvas.Data.UnitOfWork;
using CashCanvas.Services.Interfaces;
using CashCanvas.Common.ConstantHandler;
using System;
using System.Threading.Tasks;
using CashCanvas.Data.Models;

namespace CashCanvas.Services.Services
{
    public class ReminderService(IUnitOfWork unitOfWork) : IReminderService
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;

        /// <summary>
        /// Set Reminders on bills with UserID, BillId, Reminder Days
        /// </summary>
    
        public async Task<ResponseResult<bool>> SetReminderAsync(Guid billId, int days, Guid userId)
        {
            try
            {
                ResponseResult<bool> response = new();

                if (billId == Guid.Empty || userId == Guid.Empty || days <= 0)
                {
                    response.Message = MessageHelper.GetWarningMessage(WarningOperationType.InvalidInput, Constants.REMINDER);
                    response.Status = ResponseStatus.Warning;
                    return response;
                }

                Bill? bill = await _unitOfWork.Bills.GetByIdAsync(billId);
                if (bill == null)
                {
                    response.Message = MessageHelper.GetInfoMessage(InfoOperationType.NoRecordsFound, Constants.REMINDER);
                    response.Status = ResponseStatus.Warning;
                    return response;
                }

                DateTime dueDate = bill.NextDueDate ?? bill.DueDate;
                Reminder reminder = new ()
                {
                    BillId = billId,
                    UserId = userId,
                    ReminderDate = dueDate.AddDays(-days),
                    CreatedAt = DateTime.Now,
                    IsContinued = true
                };

                await _unitOfWork.Reminders.AddAsync(reminder);
                int result = await _unitOfWork.CompleteAsync();

                response.Message = result > 0
                    ? MessageHelper.GetSuccessMessage(OperationType.Add, Constants.REMINDER)
                    : MessageHelper.GetErrorMessage(OperationType.Add, Constants.REMINDER);
                response.Status = result > 0 ? ResponseStatus.Success : ResponseStatus.Error;
                response.Data = result > 0;

                return response;
            }
            catch (Exception ex)
            {
                throw new Exception(MessageHelper.GetErrorMessage(OperationType.Add, Constants.REMINDER), ex);
            }
        }

        public async Task<ResponseResult<bool>> UpdateRemindersForBillAsync(Guid billId, int daysDelta)
        {
            try
            {
                List<Reminder> reminders = await _unitOfWork.Reminders.GetListAsync(r => r.BillId == billId && r.IsContinued);
                foreach (Reminder reminder in reminders)
                {
                    reminder.ReminderDate = reminder.ReminderDate.AddDays(-daysDelta);
                    reminder.ModifiedAt = DateTime.Now;
                }
                _unitOfWork.Reminders.UpdateRange(reminders);
                int result = await _unitOfWork.CompleteAsync();
                return new ResponseResult<bool>
                {
                    Data = result > 0,
                    Status = result > 0 ? ResponseStatus.Success : ResponseStatus.Error,
                    Message = result > 0
                        ? MessageHelper.GetSuccessMessage(OperationType.Update, Constants.REMINDER)
                        : MessageHelper.GetErrorMessage(OperationType.Update, Constants.REMINDER)
                };
            }
            catch (Exception ex)
            {
                throw new Exception(MessageHelper.GetErrorMessage(OperationType.Update, Constants.REMINDER), ex);
            }
        }

        public async Task<ResponseResult<bool>> DeleteRemindersForBillAsync(Guid billId)
        {
            try
            {
                List<Reminder> reminders = await _unitOfWork.Reminders.GetListAsync(r => r.BillId == billId && r.IsContinued);
                foreach (Reminder reminder in reminders)
                {
                    reminder.IsContinued = false;
                    reminder.ModifiedAt = DateTime.Now;
                }
                _unitOfWork.Reminders.UpdateRange(reminders);
                int result = await _unitOfWork.CompleteAsync();
                return new ResponseResult<bool>
                {
                    Data = result > 0,
                    Status = result > 0 ? ResponseStatus.Success : ResponseStatus.Error,
                    Message = result > 0
                        ? MessageHelper.GetSuccessMessage(OperationType.Delete, Constants.REMINDER)
                        : MessageHelper.GetErrorMessage(OperationType.Delete, Constants.REMINDER)
                };
            }
            catch (Exception ex)
            {
                throw new Exception(MessageHelper.GetErrorMessage(OperationType.Delete, Constants.REMINDER), ex);
            }
        }
    }
}