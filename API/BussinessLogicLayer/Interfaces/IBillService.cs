using CashCanvas.Core.Beans;
using CashCanvas.Core.DTOs;

namespace CashCanvas.Services.Interfaces;

public interface IBillService
{
    Task<List<BillDTO>> GetAllBillsAsync(Guid userId,PaginationDetails pagination);
    Task<BillDTO?> GetBillByIdAsync( Guid billId);
    Task<ResponseResult<int>> CreateBillAsync(BillDTO billDTO);
    Task<ResponseResult<bool>> UpdateBillAsync(BillDTO billDTO);
    Task<ResponseResult<bool>> MoveToTrashAsync( Guid billId);
    Task<ResponseResult<bool>> PayBillAsync(PaymentCreationDTO paymentDTO);
    Task<List<PaymentHistoryDTO>> GetPaymentHistory(Guid billId);
    Task<List<BillExportDTO>> GetExortBillsAsync(Guid userId);
    Task<ResponseResult<bool>> SkipBillForThisPeriod(PaymentHistoryDTO paymentHistory);
}
