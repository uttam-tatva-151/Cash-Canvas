using CashCanvas.Core.Beans;
using CashCanvas.Core.Beans.Enums;
using CashCanvas.Core.DTOs;
using Microsoft.EntityFrameworkCore;
using CashCanvas.Data.Models;
using CashCanvas.Data.UnitOfWork;
using CashCanvas.Services.Interfaces;
using CashCanvas.Common.DateTimeHandler;
using CashCanvas.Common.ConstantHandler;

namespace CashCanvas.Services.Services;

public class BillService(IUnitOfWork unitOfWork) : IBillService 
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    /// <summary>
    /// Retrieves all bills for the specified user with pagination, computing payment and period status for each bill.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <param name="pagination">Pagination details for filtering bills.</param>
    /// <returns>List of BillDTO with current status information.</returns>
    public async Task<List<BillDTO>> GetAllBillsAsync(Guid userId, PaginationDetails pagination)
    {
        try
        {
            IEnumerable<Bill> bills = await GetBillsAsyncQuery(userId,pagination);
            if (!bills.Any())
            {
                return [];
            }

            List<BillDTO> result = [.. bills.Select(bill =>
                {
                    (DateTime periodStart, DateTime periodEnd) = DateIntervalHelper.GetCurrentBillingPeriod(Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency frequency) ? frequency : BillFrequency.OneTime, bill.DueDate, DateTime.Now);

                        List<(DateTime Start, DateTime End)> periods = GeneratePeriods(bill.DueDate, Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency billFrequency) ? billFrequency : BillFrequency.OneTime, DateTime.Now);
                        HashSet<DateTime> paidPeriods = AssignPaymentsToPeriods(bill.Payments, periods);
                        int missedIntervals = periods.Count(period => !paidPeriods.Contains(period.Start));

                    bool isPaid = bill.Payments
                        .Any(payment =>
                            payment.PaymentDate >= periodStart &&
                            payment.PaymentDate < periodEnd &&
                            payment.Status == PaymentStatus.Complete.ToString());
                    bool IsSkipped = bill.Payments
                        .Any(payment =>
                            payment.PaymentDate >= periodStart &&
                            payment.PaymentDate < periodEnd &&
                            payment.Status == PaymentStatus.Skipped.ToString());
                    DateTime nextDueDate = missedIntervals == 0
                        ? (isPaid ? DateIntervalHelper.GetPeriodEnd(periodEnd.AddDays(1), Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency billFrequency1) ? billFrequency1 : BillFrequency.OneTime) : periodEnd)
                        : periods.First(period => !paidPeriods.Contains(period.Start)).Start;

                        return new BillDTO(){
                                        BillId = bill.BillId,
                                        Amount = bill.Amount,
                                        Title = bill.Title,
                                        PaymentMethod = Enum.TryParse<PaymentMethod>(bill.PaymentMethod, out PaymentMethod paymentMethod) ? paymentMethod : PaymentMethod.Unknown,
                                        Frequency = Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency frequency1) ? frequency1 : BillFrequency.OneTime,
                                        DueDate = bill.NextDueDate ?? bill.DueDate,
                                        ReminderDay = bill.ReminderDay,
                                        Notes = bill.Notes ?? string.Empty,
                                        CreatedAt = bill.CreatedAt,
                                        IsContinued = bill.IsContinued,
                                        IsPaid = isPaid,
                                        IsSkipped = IsSkipped,
                                        LastUnpaidDueDate = nextDueDate,
                                        TotalIntervals = periods.Count,
                                        MissedIntervals = missedIntervals
                         };
                })];
            return result;
        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.BILL_LIST), ex);
        }
    }

    /// <summary>
    /// Retrieves the payment history view models for a bill, mapping payments to billing periods.
    /// </summary>
    /// <param name="billId">Unique identifier of the bill.</param>
    /// <returns>List of PaymentHistoryDTO for each period.</returns>
    public async Task<List<PaymentHistoryDTO>> GetPaymentHistory(Guid billId)
    {
        try
        {
            Bill? bill = await _unitOfWork.Bills.GetFirstOrDefaultAsync(t => t.BillId == billId && t.IsContinued,
                                                                          q => q.Include(b => b.Payments))
                                                                        ?? throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.BILL));

            List<Payment> payments = [.. bill.Payments.Where(p => p.PaymentDate.Date >= bill.DueDate.Date)];
            List<(DateTime StartDate, DateTime EndDate)> periods = GeneratePeriods(bill.DueDate, Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency billFrequency) ? billFrequency : BillFrequency.OneTime, DateTime.Now);

            (DateTime StartDate, DateTime EndDate) currentPeriod = DateIntervalHelper.GetCurrentPeriod(bill.DueDate, Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency frequency) ? frequency : BillFrequency.OneTime, DateTime.Now);
            if (periods.Count == 0 || periods.Last().EndDate < currentPeriod.EndDate)
                periods.Add(currentPeriod);

            return MapPaymentsToPeriodsAdvanced(periods, payments, billId);
        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.PAYMENT_LIST), ex);
        }
    }

    /// <summary>
    /// Retrieves detailed bill information for the specified bill ID.
    /// </summary>
    /// <param name="billId">Unique identifier of the bill.</param>
    /// <returns>BillDTO if found, otherwise throws exception.</returns>
    public async Task<BillDTO?> GetBillByIdAsync(Guid billId)
    {
        try
        {
            Bill? bill = await _unitOfWork.Bills.GetFirstOrDefaultAsync(t => t.BillId == billId && t.IsContinued)
                                                ?? throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.BILL));

            return new BillDTO()
            {
                BillId = bill.BillId,
                UserId = bill.UserId,
                Amount = bill.Amount,
                PaymentMethod = Enum.TryParse<PaymentMethod>(bill.PaymentMethod, out PaymentMethod paymentMethod) ? paymentMethod : PaymentMethod.Unknown,
                Notes = bill.Notes,
                Title = bill.Title,
                DueDate = bill.NextDueDate ?? bill.DueDate,
                Frequency = Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency billFrequency) ? billFrequency : BillFrequency.OneTime,
                ReminderDay = bill.ReminderDay,
                IsContinued = bill.IsContinued,
                CreatedAt = bill.CreatedAt
            };
        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.BILL_LIST), ex);
        }
    }

    /// <summary>
    /// Creates a new bill and synchronizes notifications.
    /// </summary>
    /// <param name="billDTO">The bill details to create.</param>
    /// <returns>ResponseResult with the result of the operation.</returns>
    /// <exception cref="Exception">Throws with a fetch error message if an error occurs.</exception>
    public async Task<ResponseResult<int>> CreateBillAsync(BillDTO billDTO)
    {
        try
        {
            ResponseResult<int> response = new();
            if (billDTO == null)
            {
                response.Status = ResponseStatus.Error;
                response.Message = MessageHelper.GetErrorMessage(OperationType.Read, Constants.BILL);
                return response;
            }
            Bill bill = new()
            {
                BillId = Guid.NewGuid(),
                UserId = billDTO.UserId,
                Amount = billDTO.Amount,
                PaymentMethod = billDTO.PaymentMethod.ToString(),
                Notes = billDTO.Notes,
                Title = billDTO.Title,
                DueDate = billDTO.DueDate,
                NextDueDate = billDTO.DueDate,
                Frequency = billDTO.Frequency.ToString(),
                ReminderDay = billDTO.ReminderDay,
                IsContinued = billDTO.IsContinued,
                CreatedAt = DateTime.Now,

            };
            bill.DueDate = billDTO.DueDate.ToUniversalTime();
            bill.NextDueDate = billDTO.DueDate.ToUniversalTime();
            await _unitOfWork.Bills.AddAsync(bill);

            int result = await _unitOfWork.CompleteAsync();
            if (result > 0)
            {
                // await _notificationService.SyncBillWithNotificationsAsync(bill.UserId, bill, Constants.DATABASE_ACTION_CREATE);
                response.Status = ResponseStatus.Success;
                response.Message = MessageHelper.GetSuccessMessage(OperationType.Add, Constants.BILL);
                response.Data = result;
            }
            else
            {
                response.Status = ResponseStatus.Error;
                response.Message = MessageHelper.GetErrorMessage(OperationType.Add, Constants.BILL);
                response.Data = result;

            }
            return response;
        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.BILL_LIST), ex);
        }
    }

    /// <summary>
    /// Soft deletes a bill and its reminders by marking them as not continued, then synchronizes notifications.
    /// </summary>
    /// <param name="billId">The unique identifier of the bill to move to trash.</param>
    /// <returns>ResponseResult indicating success or failure of the operation.</returns>
    /// <exception cref="Exception">Throws with a fetch error message if operation fails.</exception>
    public async Task<ResponseResult<bool>> MoveToTrashAsync(Guid billId)
    {
        try
        {
            ResponseResult<bool> response = new();
            Bill? bill = await _unitOfWork.Bills.GetFirstOrDefaultAsync(t => t.BillId == billId);
            if (bill == null)
            {
                response.Status = ResponseStatus.Error;
                response.Message = MessageHelper.GetErrorMessage(OperationType.Read, Constants.BILL);
                response.Data = false;
                return response;
            }
            bill.IsContinued = false;
            bill.ModifiedAt = DateTime.Now;
            _unitOfWork.Bills.Update(bill);


            IEnumerable<Reminder> reminders = await _unitOfWork.Reminders.GetListAsync(t => t.BillId == billId);

            if (reminders.Any())
            {
                foreach (Reminder reminder in reminders)
                {
                    reminder.IsContinued = false;
                    reminder.ModifiedAt = DateTime.Now;
                }
                _unitOfWork.Reminders.UpdateRange(reminders);
            }
            int result = await _unitOfWork.CompleteAsync();
            if (result > 0)
            {
                // await _notificationService.SyncBillWithNotificationsAsync(bill.UserId, bill, Constants.DATABASE_ACTION_DELETE);
                response.Status = ResponseStatus.Success;
                response.Message = MessageHelper.GetSuccessMessage(OperationType.Delete, Constants.BILL);
                response.Data = true;
            }
            else
            {
                response.Status = ResponseStatus.Error;
                response.Message = MessageHelper.GetErrorMessage(OperationType.Delete, Constants.BILL);
                response.Data = false;
            }
            return response;

        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.BILL_LIST), ex);
        }
    }

    /// <summary>
    /// Updates an existing bill with new details and synchronizes notifications.
    /// </summary>
    /// <param name="billDTO">The updated bill data.</param>
    /// <returns>ResponseResult indicating the outcome of the update operation.</returns>
    /// <exception cref="Exception">Throws with a fetch error message if the update fails.</exception>
    public async Task<ResponseResult<bool>> UpdateBillAsync(BillDTO billDTO)
    {
        try
        {
            ResponseResult<bool> response = new();
            Bill? bill = await _unitOfWork.Bills.GetFirstOrDefaultAsync(t => t.BillId == billDTO.BillId && t.IsContinued);
            if (bill == null)
            {
                response.Status = ResponseStatus.Error;
                response.Message = MessageHelper.GetErrorMessage(OperationType.Read, Constants.BILL);
                response.Data = false;
                return response;
            }
            int daysDelta = ((bill.NextDueDate ?? bill.DueDate) - billDTO.DueDate.ToUniversalTime()).Days;

            bill.Amount = billDTO.Amount;
            bill.PaymentMethod = billDTO.PaymentMethod.ToString();
            bill.Notes = billDTO.Notes;
            bill.Title = billDTO.Title;
            bill.NextDueDate = billDTO.DueDate.ToUniversalTime();
            bill.Frequency = billDTO.Frequency.ToString();
            bill.ReminderDay = billDTO.ReminderDay;
            bill.IsContinued = billDTO.IsContinued;
            bill.ModifiedAt = DateTime.Now;

            _unitOfWork.Bills.Update(bill);

            int result = await _unitOfWork.CompleteAsync();
            if (result > 0)
            {
                // await _notificationService.SyncBillWithNotificationsAsync(bill.UserId, bill, Constants.DATABASE_ACTION_UPDATE);
                await UpdateRemindersForBillAsync(bill.BillId, daysDelta);
                response.Status = ResponseStatus.Success;
                response.Message = MessageHelper.GetSuccessMessage(OperationType.Update, Constants.BILL);
                response.Data = true;
            }
            else
            {
                response.Status = ResponseStatus.Error;
                response.Message = MessageHelper.GetErrorMessage(OperationType.Update, Constants.BILL);
                response.Data = false;
            }
            return response;

        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.BILL_LIST), ex);
        }
    }

    /// <summary>
    /// Pays a bill by creating a payment for the earliest unpaid period (or as late if overdue),
    /// updates the bill's next due date, and persists changes.
    /// </summary>
    /// <param name="paymentDTO">The payment details to apply.</param>
    /// <returns>
    /// ResponseResult indicating success or failure of the pay operation.
    /// </returns>
    /// <exception cref="Exception">Throws if update operation fails, including the underlying exception.</exception>
    public async Task<ResponseResult<bool>> PayBillAsync(PaymentCreationDTO paymentDTO)
    {
        Bill? bill = await _unitOfWork.Bills.GetFirstOrDefaultAsync(
            t => t.BillId == paymentDTO.BillId && t.IsContinued,
            q => q.Include(b => b.Payments));

        if (bill == null)
            return new ResponseResult<bool>
            {
                Status = ResponseStatus.Error,
                Message = MessageHelper.GetErrorMessage(OperationType.Read, Constants.BILL),
                Data = false
            };

        List<(DateTime Start, DateTime End)> periods = GeneratePeriods(bill.DueDate, Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency billFrequency) ? billFrequency : BillFrequency.OneTime, DateTime.Now);
        periods.Add(DateIntervalHelper.GetCurrentBillingPeriod(Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency frequency) ? frequency : BillFrequency.OneTime, bill.DueDate, DateTime.Now));
        HashSet<DateTime> paidPeriods = AssignPaymentsToPeriods(bill.Payments, periods);
        (DateTime start, DateTime _) = FindEarliestUnpaidPeriod(periods, paidPeriods);

        PaymentStatus status = start < (periods.Count > 0 ? periods[^1].Start.Date : DateTime.Now.Date) ? PaymentStatus.Late : PaymentStatus.Complete;
        DateTime appliedPeriodStart = status == PaymentStatus.Late ? start : (periods.Count > 0 ? periods[^1].Start : DateTime.Now);

        if (periods.Count != 0)
        {
            DateTime nextStart = periods.OrderByDescending(p => p.End).First().End.AddDays(1);
            bill.NextDueDate = DateIntervalHelper.GetPeriodEnd(nextStart, Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency frequency1) ? frequency1 : BillFrequency.OneTime);
        }
        else
        {
            // Handle the case where there are no periods. Fallback value or throw descriptive error.
            bill.NextDueDate = DateIntervalHelper.GetPeriodEnd(DateTime.Now, Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency billFrequency1) ? billFrequency1 : BillFrequency.OneTime); // or some other logic
        }
        Payment payment = BuildPayment(paymentDTO, status);

        _unitOfWork.Bills.Update(bill);
        await _unitOfWork.Payments.AddAsync(payment);

        int result = await _unitOfWork.CompleteAsync();
        if (result > 0 && payment.Status == PaymentStatus.Complete.ToString())
        {
            await DeleteRemindersForBillAsync(bill.BillId);
        }
        return new ResponseResult<bool>
        {
            Status = result > 0 ? ResponseStatus.Success : ResponseStatus.Error,
            Message = result > 0 ?
                MessageHelper.GetSuccessMessage(OperationType.Update,Constants.BILL) :
                MessageHelper.GetErrorMessage(OperationType.Update, Constants.BILL),
            Data = result > 0
        };
    }

    /// <summary>
    /// Retrieves and exports the user's continued bills from the last 3 months.
    /// </summary>
    /// <param name="userId">The user's unique identifier.</param>
    /// <returns>List of BillExportDTO for export.</returns>
    /// <exception cref="Exception">Thrown if no continued bills are found or on fetch error.</exception>
    public async Task<List<BillExportDTO>> GetExortBillsAsync(Guid userId)
    {
        PaginationDetails pagination = new()
        {
            ToDate = DateTime.Now,
            FromDate = DateTime.Now.AddMonths(-3)
        };
        List<Bill> bills = [.. (await GetBillsAsyncQuery(userId, pagination)).Where(b => b.IsContinued)];

        if (bills.Count == 0)
            throw new Exception(MessageHelper.GetInfoMessage(InfoOperationType.NoRecordsFound,Constants.BILL_LIST));

        return CreateBillExportList(bills);
    }

    /// <summary>
    /// Set Reminders on bills with UserID, BillId, Reminder Days
    /// </summary>
    public async Task<ResponseResult<bool>> SkipBillForThisPeriod(PaymentHistoryDTO paymentHistory)
    {
        try
        {
            ResponseResult<bool> response = new();
            if (paymentHistory == null || paymentHistory.BillId == Guid.Empty || paymentHistory.UserId == Guid.Empty)
            {
                response.Message = MessageHelper.GetWarningMessage(WarningOperationType.InvalidInput,Constants.PAYMENT);
                response.Status = ResponseStatus.Warning;
                return response;
            }
            paymentHistory.PeriodStart = paymentHistory.PeriodStart.ToUniversalTime();
            Payment newPayment = new()
            {
                BillId = paymentHistory.BillId,
                AmountPaid = 0,
                UserId = paymentHistory.UserId ?? Guid.Empty,
                PaymentDate = paymentHistory.PeriodStart.AddDays(1),
                PaymentMethod = PaymentMethod.Wallet.ToString(),
                Status = PaymentStatus.Skipped.ToString(),
                CreatedAt = DateTime.Now
            };
            await _unitOfWork.Payments.AddAsync(newPayment);
            int result = await _unitOfWork.CompleteAsync();
            if (result > 0)
            {
                response.Message = MessageHelper.GetSuccessMessage(OperationType.Add,Constants.PAYMENT);
                response.Status = ResponseStatus.Success;
                response.Data = true;
            }
            else
            {
                response.Message = MessageHelper.GetErrorMessage(OperationType.Add,Constants.REMINDER);
                response.Status = ResponseStatus.Error;
                response.Data = false;
            }
            return response;

        }
        catch (Exception ex)
        {
            throw new Exception(MessageHelper.GetErrorMessage(OperationType.Update, Constants.PAYMENT), ex);
        }
    }

    #region  Helpers

    /// <summary>
    /// When the due date of a bill is updated, this method updates all related reminders for that bill
    /// to reflect the new due date, ensuring reminders stay in sync with the bill.
    /// </summary>
    private async Task UpdateRemindersForBillAsync(Guid billId, int days)
    {
        List<Reminder> reminders = await _unitOfWork.Reminders.GetListAsync(r => r.BillId == billId && !r.IsContinued);

        foreach (Reminder reminder in reminders)
        {
            reminder.ReminderDate = reminder.ReminderDate.AddDays(-days);
            reminder.ModifiedAt = DateTime.Now;
        }
        _unitOfWork.Reminders.UpdateRange(reminders);

        await _unitOfWork.CompleteAsync();
    }

    /// <summary>
    /// Delete Reminders for paid bills 
    /// </summary>
    /// <param name="billId">bill id for delete reminders</param>
    private async Task DeleteRemindersForBillAsync(Guid billId)
    {
        List<Reminder> reminders = await _unitOfWork.Reminders.GetListAsync(r => r.BillId == billId && !r.IsContinued);

        foreach (Reminder reminder in reminders)
        {
            reminder.IsContinued = true;
            reminder.ModifiedAt = DateTime.Now;
        }
        _unitOfWork.Reminders.UpdateRange(reminders);

        await _unitOfWork.CompleteAsync();
    }

    /// <summary>
    /// Creates a list of export view models from the provided bills, summarizing payment history and bill details.
    /// </summary>
    /// <param name="bills">A collection of Bill objects to export.</param>
    /// <returns>List of BillExportDTO containing export-ready bill data.</returns>
    private static List<BillExportDTO> CreateBillExportList(IEnumerable<Bill> bills)
    {
        List<BillExportDTO> exportList = [];

        foreach (Bill bill in bills)
        {
            ICollection<Payment> payments = bill.Payments;
            IEnumerable<Payment> completePayments = payments.Where(p => p.Status == PaymentStatus.Complete.ToString());

            Payment? lastPaidPayment = completePayments.OrderByDescending(p => p.PaymentDate).FirstOrDefault();
            decimal totalPaid = completePayments.Sum(p => p.AmountPaid);

            int totalPeriods = GeneratePeriods(bill.DueDate, Enum.TryParse<BillFrequency>(bill.Frequency, out BillFrequency billFrequency) ? billFrequency : BillFrequency.OneTime, DateTime.Now).Count;
            int skippedCount = payments.Count(p => p.Status == PaymentStatus.Skipped.ToString());
            int completedOrLateCount = payments.Count(p => p.Status == PaymentStatus.Complete.ToString() || p.Status == PaymentStatus.Late.ToString());
            int missedCount = totalPeriods - skippedCount - completedOrLateCount;

            exportList.Add(new BillExportDTO
            {
                Title = bill.Title,
                Amount = bill.Amount,
                DueDate = bill.DueDate,
                Frequency = bill.Frequency.ToString(),
                PaymentMethod = bill.PaymentMethod.ToString(),
                LastPaidDate = lastPaidPayment?.PaymentDate,
                TotalPaid = totalPaid,
                MissedCount = missedCount,
                SkippedCount = skippedCount
            });
        }

        return exportList;
    }

    /// <summary>
    /// Generates a list of periods, each represented by a start and end date, 
    /// from the given due date up to (and including) the specified date using the given frequency.
    /// </summary>
    /// <param name="dueDate">The starting date for the first period.</param>
    /// <param name="frequency">The billing frequency (e.g., monthly, weekly).</param>
    /// <param name="upTo">Generate periods up to this date.</param>
    /// <returns>List of (Start, End) tuples for each period within the range.</returns>
    private static List<(DateTime Start, DateTime End)> GeneratePeriods(
        DateTime dueDate, BillFrequency frequency, DateTime upTo)
    {
        List<(DateTime Start, DateTime End)> periods = [];
        DateTime start = dueDate;

        while (true)
        {
            DateTime end = DateIntervalHelper.GetPeriodEnd(start, frequency);
            if (end > upTo.AddDays(1)) break;
            periods.Add((start, end));
            start = end;
        }
        return periods;
    }

    /// <summary>
    /// Determines which periods are considered paid based on a collection of payments.
    /// First, periods covered by Complete payments are marked as paid.
    /// Then, remaining unpaid periods are assigned one-by-one to any available Late payments (in chronological order).
    /// Each late payment fills at most one unpaid period.
    /// </summary>
    /// <param name="payments">A collection of Payment objects, each with a date and status.</param>
    /// <param name="periods">A list of periods, each defined by a start and end date.</param>
    /// <returns>
    /// A HashSet of DateTime values corresponding to the start dates of periods that are considered paid
    /// (by either Complete or Late payment).
    /// </returns>
    private static HashSet<DateTime> AssignPaymentsToPeriods(ICollection<Payment> payments,
                                                                List<(DateTime Start, DateTime End)> periods)
    {
        HashSet<DateTime> paidPeriods = [];

        // Assign periods paid by COMPLETE payments
        foreach (Payment payment in payments)
        {
            if (payment.Status == PaymentStatus.Complete.ToString())
            {
                foreach ((DateTime Start, DateTime End) period in periods)
                {
                    if (payment.PaymentDate.Date >= period.Start.Date && payment.PaymentDate.Date <= period.End.Date)
                    {
                        paidPeriods.Add(period.Start);
                        break;
                    }
                }
            }
        }

        // Assign LATE payments to remaining periods, one by one
        List<(DateTime Start, DateTime End)> unpaidPeriods = [.. periods
                                                                    .Where(p => !paidPeriods.Contains(p.Start))
                                                                    .OrderBy(p => p.Start)];

        List<Payment> latePayments = [.. payments
                                                .Where(x => x.Status == PaymentStatus.Late.ToString())
                                                .OrderBy(x => x.PaymentDate)];

        for (int i = 0; i < latePayments.Count && i < unpaidPeriods.Count; i++)
        {
            paidPeriods.Add(unpaidPeriods[i].Start);
        }

        return paidPeriods;
    }


    /// <summary>
    /// Returns the earliest period whose start date is not present in the set of paid periods.
    /// If all periods are paid, returns the latest period; if no periods exist, returns (DateTime.MinValue, DateTime.MinValue).
    /// </summary>
    /// <param name="periods">A list of periods, each with a start and end date.</param>
    /// <param name="paidPeriods">A set of period start dates that are already paid.</param>
    /// <returns>The earliest unpaid period, the latest period if all are paid, or MinValue tuple if none exist.</returns>
    private static (DateTime Start, DateTime End) FindEarliestUnpaidPeriod(
        List<(DateTime Start, DateTime End)> periods, HashSet<DateTime> paidPeriods)
    {
        // Return first unpaid period, or latest if all are paid, or MinValue if list is empty
        return periods.FirstOrDefault(p => !paidPeriods.Contains(p.Item1),
            periods.Count > 0 ? periods[^1] : (DateTime.MinValue, DateTime.MinValue));
    }

    /// <summary>
    /// Builds a Payment entity from the view model and status.
    /// </summary>
    /// <param name="paymentDTO">The payment view model.</param>
    /// <param name="status">The payment status.</param>
    /// <returns>Constructed Payment object.</returns>
    private static Payment BuildPayment(PaymentCreationDTO paymentDTO, PaymentStatus status)
    {
        Payment payment = new()
        {
            BillId = paymentDTO.BillId,
            AmountPaid = paymentDTO.AmountPaid,
            PaymentDate = paymentDTO.PaymentDate.ToUniversalTime(),
            Status = status.ToString(),
            CreatedAt = DateTime.Now,
            Notes = paymentDTO.Notes,
            UserId = paymentDTO.UserId,
        };
        return payment;
    }

    /// <summary>
    /// Maps payments (Complete, Late, Skipped) to their corresponding periods, returning a list of payment history view models.
    /// Skipped payments are matched by date; Complete/Late payments are assigned to the earliest unmatched period.
    /// Periods with no payment/skipped are marked as missed.
    /// </summary>
    /// <param name="periods">List of periods (start and end dates).</param>
    /// <param name="payments">List of payments to assign.</param>
    /// <returns>Ordered list of PaymentHistoryDTO, with payment/skipped/missed status for each period.</returns>
    public static List<PaymentHistoryDTO> MapPaymentsToPeriodsAdvanced(
        List<(DateTime Start, DateTime End)> periods,
        List<Payment> payments, Guid billId)
    {
        periods = [.. periods.OrderBy(p => p.Start)];
        List<Payment> orderedPayments = [.. payments
            .Where(p => p.Status == PaymentStatus.Complete.ToString()
         || p.Status == PaymentStatus.Late.ToString()
         || p.Status == PaymentStatus.Skipped.ToString())
            .OrderByDescending(p => p.PaymentDate)];

        List<PaymentHistoryDTO> result = [];
        HashSet<int> assigned = [];

        // 1. Assign Skipped payments by period matching
        for (int i = 0; i < periods.Count; i++)
        {
            Payment? skip = orderedPayments.FirstOrDefault(p =>
                p.Status == PaymentStatus.Skipped.ToString() &&
                p.PaymentDate.Date >= periods[i].Start.Date &&
                p.PaymentDate.Date < periods[i].End.Date);

            if (skip != null)
            {
                result.Add(new PaymentHistoryDTO
                {
                    PeriodStart = periods[i].Start,
                    PeriodEnd = periods[i].End,
                    IsPaid = false,
                    IsSkipped = true,
                    PaidAmount = null,
                    PaidDate = skip.PaymentDate,
                    PaymentId = skip.PaymentId,
                    BillId = billId
                });
                assigned.Add(i);
            }
        }

        // 2. Assign Complete/Late payments to earliest unassigned period
        int paymentIdx = 0;
        for (int i = 0; i < periods.Count && paymentIdx < orderedPayments.Count; i++)
        {
            if (assigned.Contains(i))
                continue;

            Payment payment = orderedPayments[paymentIdx];
            if (payment.Status == PaymentStatus.Complete.ToString() || payment.Status == PaymentStatus.Late.ToString())
            {
                result.Add(new PaymentHistoryDTO
                {
                    PeriodStart = periods[i].Start,
                    PeriodEnd = periods[i].End,
                    IsPaid = true,
                    IsSkipped = false,
                    PaidAmount = payment.AmountPaid,
                    PaidDate = payment.PaymentDate,
                    PaymentId = payment.PaymentId,
                    BillId = billId
                });
                paymentIdx++;
            }
        }

        // 3. Mark remaining as missed
        for (int i = 0; i < periods.Count; i++)
        {
            if (!result.Any(r => r.PeriodStart == periods[i].Start && r.PeriodEnd == periods[i].End))
            {
                result.Add(new PaymentHistoryDTO
                {
                    PeriodStart = periods[i].Start,
                    PeriodEnd = periods[i].End,
                    IsPaid = false,
                    IsSkipped = false,
                    PaidAmount = null,
                    PaidDate = null,
                    PaymentId = null,
                    BillId = billId
                });
            }
        }

        return [.. result.OrderBy(r => r.PeriodStart)];
    }

    private async Task<IEnumerable<Bill>> GetBillsAsyncQuery(Guid userId, PaginationDetails pagination)
    {
        return await _unitOfWork.Bills.GetFilteredAsync<Bill>(
                    baseFilter: b => b.UserId == userId
                        && (pagination.TimeFilter == TimeFilterType.AllTime
                            || (pagination.TimeFilter == TimeFilterType.Custom
                                ? b.CreatedAt >= pagination.FromDate && b.CreatedAt <= pagination.ToDate
                                : b.CreatedAt >= TimeFilterHelper.GetStartDate(pagination.TimeFilter)))
                        && (string.IsNullOrEmpty(pagination.SearchTerm) || b.Title.ToLower().Contains(pagination.SearchTerm.ToLower())),
                    pagination: pagination,
                    include: q => q.Include(b => b.Payments),
                    sort: q =>
                    {
                        return (pagination.SortBy?.ToLower()) switch
                        {
                            "name" => pagination.IsAscending ? q.OrderBy(b => b.Title) : q.OrderByDescending(b => b.Title),
                            "amount" => pagination.IsAscending ? q.OrderBy(b => b.Amount) : q.OrderByDescending(b => b.Amount),
                            "due" => pagination.IsAscending ? q.OrderBy(b => b.DueDate) : q.OrderByDescending(b => b.DueDate),
                            _ => q.OrderByDescending(b => b.CreatedAt),
                        };

                    },
                    deletedFilter: b => !b.IsContinued,
                    modifiedAtSelector: b => b.ModifiedAt ?? b.CreatedAt,
                    continuedSelector: b => b.IsContinued
                );
    }
    #endregion
}
