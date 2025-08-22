using CashCanvas.Common.ConstantHandler;
using CashCanvas.Core.Beans;
using CashCanvas.Core.DTOs;
using CashCanvas.Services.Interfaces;
using CashCanvas.WebApi.Middlewares;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CashCanvas.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BillController(IBillService billService) : ControllerBase
{
    private readonly IBillService _billService = billService;

    // GET: api/Bill
    [HttpGet]
    public async Task<ActionResult<List<BillDTO>>> GetBills([FromQuery] PaginationDetails pagination)
    {
        Guid userId = User.GetUserId();
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "User not found." });

        List<BillDTO> bills = await _billService.GetAllBillsAsync(userId, pagination);
        return Ok(new { bills, pagination });
    }

    // GET: api/Bill/payment-history/{billId}
    [HttpGet("payment-history/{billId:guid}")]
    public async Task<ActionResult<List<PaymentHistoryDTO>>> GetPaymentHistory(Guid billId)
    {
        List<PaymentHistoryDTO> history = await _billService.GetPaymentHistory(billId);
        return Ok(history);
    }

    // POST: api/Bill
    [HttpPost]
    public async Task<ActionResult<ResponseResult<int>>> CreateBill([FromBody] BillDTO billViewModel)
    {
        if (billViewModel == null)
            return BadRequest(new { message = "Invalid input." });

        billViewModel.UserId = User.GetUserId();
        ResponseResult<int> response = await _billService.CreateBillAsync(billViewModel);
        return Ok(response);
    }

    // GET: api/Bill/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BillDTO>> GetBill(Guid id)
    {
        if (id == Guid.Empty)
            return BadRequest(new { message = "Invalid bill id." });

        BillDTO? bill = await _billService.GetBillByIdAsync(id);
        if (bill == null || bill.UserId != User.GetUserId())
            return NotFound(new { message = "Bill not found." });

        return Ok(bill);
    }

    // PUT: api/Bill/{id}
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ResponseResult<bool>>> UpdateBill(Guid id, [FromBody] BillDTO bill)
    {
        if (bill == null || bill.BillId == Guid.Empty || id != bill.BillId || bill.UserId != User.GetUserId())
            return BadRequest(new { message = "Invalid bill data." });

        ResponseResult<bool> response = await _billService.UpdateBillAsync(bill);
        return Ok(response);
    }

    // POST: api/Bill/pay
    [HttpPost("pay")]
    public async Task<ActionResult<ResponseResult<bool>>> PayBill([FromBody] PaymentCreationDTO paymentViewModel)
    {
        if (paymentViewModel == null || paymentViewModel.BillId == Guid.Empty)
            return BadRequest(new { message = "Invalid payment data." });

        paymentViewModel.UserId = User.GetUserId();
        ResponseResult<bool> response = await _billService.PayBillAsync(paymentViewModel);
        return Ok(response);
    }

    // DELETE: api/Bill/{id}
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ResponseResult<bool>>> DeleteBill(Guid id)
    {
        if (id == Guid.Empty)
            return BadRequest(new { message = "Invalid bill id." });

        ResponseResult<bool> response = await _billService.MoveToTrashAsync(id);
        return Ok(response);
    }

    // POST: api/Bill/skip-period
    [HttpPost("skip-period")]
    public async Task<ActionResult<ResponseResult<bool>>> SkipPeriod([FromBody] PaymentHistoryDTO paymentHistory)
    {
        Guid userId = User.GetUserId();
        if (paymentHistory == null || userId == Guid.Empty)
            return BadRequest(new { message = "Invalid input." });

        paymentHistory.UserId = userId;
        ResponseResult<bool> response = await _billService.SkipBillForThisPeriod(paymentHistory);
        return Ok(response);
    }

    // // GET: api/Bill/export/pdf
    // [HttpGet("export/pdf")]
    // public async Task<IActionResult> ExportPdf()
    // {
    //     Guid userId = User.GetUserId();
    //     if (userId == Guid.Empty)
    //         return Unauthorized(new { message = "User not found." });

    //     var bills = await _billService.GetExortBillsAsync(userId);
    //     byte[] pdfArray = /* Call your PDF generator service here */;
    //     string fileName = $"Bills_{DateTime.Now:dd-MM-yy}.pdf";
    //     return File(pdfArray, Constants.PDF_CONTENT_TYPE, fileName);
    // }
}