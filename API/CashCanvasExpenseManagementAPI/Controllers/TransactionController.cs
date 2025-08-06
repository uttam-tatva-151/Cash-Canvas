using CashCanvas.Common.ConstantHandler;
using CashCanvas.Core.Beans;
using CashCanvas.Core.Beans.Enums;
using CashCanvas.Services.Interfaces;
using CashCanvas.WebApi.Middlewares;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace CashCanvas.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
// public class TransactionController(ITransactionService transactionService, IHubContext<TransactionHub> hubContext) : ControllerBase
public class TransactionController(ITransactionService transactionService) : ControllerBase
{
    private readonly ITransactionService _transactionService = transactionService;
    // private readonly IHubContext<TransactionHub> _hubContext = hubContext;

    // GET: api/Transaction
    // [HttpGet]
    // public async Task<ActionResult<List<TransactionViewModel>>> GetTransactions()
    // {
    //     Guid userId = User.GetUserId();
    //     if (userId == Guid.Empty)
    //         return Unauthorized(new { message = "User not found." });

    //     List<TransactionViewModel> transactions = await _transactionService.GetTransactionListAsync(userId);
    //     return Ok(transactions);
    // }

    // GET: api/Transaction/categories
    // [HttpGet("categories")]
    // public async Task<ActionResult<List<CategoryViewModel>>> GetCategories()
    // {
    //     Guid userId = User.GetUserId();
    //     if (userId == Guid.Empty)
    //         return Unauthorized(new { message = "User not found." });

    //     List<CategoryViewModel> categories = await _transactionService.GetCategoryListAsync(userId);
    //     return Ok(categories);
    // }

    // POST: api/Transaction
    // [HttpPost]
    // public async Task<ActionResult<ResponseResult<List<CategoryViewModel>>>> AddTransaction([FromBody] TransactionViewModel newTransaction)
    // {
    //     if (newTransaction == null)
    //         return BadRequest(new { message = "Invalid transaction data." });

    //     newTransaction.UserId = User.GetUserId();
    //     var response = await _transactionService.AddTransactionAsync(newTransaction);

    //     if (response.Status == ResponseStatus.Success)
    //     {
    //         // SignalR broadcast
    //         await _hubContext.Clients.User(newTransaction.UserId.ToString()).SendAsync("TransactionAdded", newTransaction);
    //     }
    //     return Ok(response);
    // }

    // GET: api/Transaction/{id}
    // [HttpGet("{id:guid}")]
    // public async Task<ActionResult<TransactionViewModel>> GetTransaction(Guid id)
    // {
    //     if (id == Guid.Empty)
    //         return BadRequest(new { message = "Invalid transaction id." });

    //     TransactionViewModel transaction = await _transactionService.GetTransactionByIdAsync(id);
    //     if (transaction == null)
    //         return NotFound(new { message = "Transaction not found." });

    //     return Ok(transaction);
    // }

    // PUT: api/Transaction/{id}
    // [HttpPut("{id:guid}")]
    // public async Task<ActionResult<ResponseResult<bool>>> UpdateTransaction(Guid id, [FromBody] TransactionViewModel transaction)
    // {
    //     if (transaction == null || transaction.TransactionId == Guid.Empty || id != transaction.TransactionId)
    //         return BadRequest(new { message = "Invalid transaction data." });

    //     var response = await _transactionService.UpdateTransactionAsync(transaction);

    //     if (response.Status == ResponseStatus.Success)
    //     {
    //         await _hubContext.Clients.User(transaction.UserId.ToString()).SendAsync("TransactionUpdated", transaction);
    //     }
    //     return Ok(response);
    // }

    // DELETE: api/Transaction/{id}
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ResponseResult<bool>>> DeleteTransaction(Guid id)
    {
        if (id == Guid.Empty)
            return BadRequest(new { message = "Invalid transaction id." });

        // var response = await _transactionService.DeleteTransactionAsync(id);
        ResponseResult<bool> response =new();
        if (response.Status == ResponseStatus.Success)
        {
            // await _hubContext.Clients.All.SendAsync("TransactionDeleted", id);
        }
        return Ok(response);
    }

    // GET: api/Transaction/export/pdf
    // [HttpGet("export/pdf")]
    // public async Task<IActionResult> ExportPdf()
    // {
    //     Guid userId = User.GetUserId();
    //     if (userId == Guid.Empty)
    //         return Unauthorized(new { message = "User not found." });

    //     List<TransactionExportViewModel> transactions = await _transactionService.GetExortTransactionAsync(userId);
    //     string partialView = DocumentConverter.RenderPartialViewToString(Constants.EXPORT_TRANSACTION_VIEW, transactions); // You should refactor this for API usage
    //     byte[] pdfArray = StringToPdfConverter.CreatePdf(partialView);
    //     string fileName = $"Transactions_{DateTime.Now:dd-MM-yy}.pdf";
    //     return File(pdfArray, Constants.PDF_CONTENT_TYPE, fileName);
    // }

    // GET: api/Transaction/export/excel
    [HttpGet("export/excel")]
    public async Task<IActionResult> ExportExcel()
    {
        Guid userId = User.GetUserId();
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "User not found." });

        // byte[] fileBytes = await _transactionService.ExportTransactionsToExcel(userId);
        byte[] fileBytes = []; // Placeholder for actual implementation
        string fileName = $"Transactions_{DateTime.Now:dd-MM-yy}.xlsx";
        return File(fileBytes, Constants.EXCEL_CONTENT_TYPE, fileName);
    }

    // GET: api/Transaction/export/csv
    [HttpGet("export/csv")]
    public async Task<IActionResult> ExportCsv()
    {
        Guid userId = User.GetUserId();
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "User not found." });

        // byte[] fileBytes = await _transactionService.ExportTransactionsToCsv(userId);
        byte[] fileBytes = [];
        string fileName = $"Transactions_{DateTime.Now:dd-MM-yy}.csv";
        return File(fileBytes, Constants.CSV_CONTENT_TYPE, fileName);
    }

    // // POST: api/Transaction/import
    // [HttpPost("import")]
    // public async Task<IActionResult> ImportTransactions([FromForm] IFormFile file)
    // {
    //     if (file == null || file.Length == 0)
    //         return BadRequest(new { message = "No file uploaded." });

    //     Guid userId = User.GetUserId();
    //     using var memoryStream = new MemoryStream();
    //     await file.CopyToAsync(memoryStream);
    //     memoryStream.Position = 0;

    //     // var result = await _transactionService.ImportTransactionsFromCsvAsync(memoryStream, userId);
    //     // return Ok(new { report = result.Data, message = result.Message, status = result.Status });
    //     return Ok();
    // }

    // GET: api/Transaction/template
    [AllowAnonymous]
    [HttpGet("template")]
    public IActionResult DownloadCsvTemplate()
    {
        string filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "templates", "TransactionTemplate.csv");
        if (!System.IO.File.Exists(filePath))
            return NotFound(new { message = "Template file not found." });

        var bytes = System.IO.File.ReadAllBytes(filePath);
        var fileName = "TransactionTemplate.csv";
        return File(bytes, Constants.CSV_CONTENT_TYPE, fileName);
    }
}