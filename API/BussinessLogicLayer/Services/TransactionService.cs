using CashCanvas.Core.Entities;
using CashCanvas.Data.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using CashCanvas.Services.Interfaces;
using CashCanvas.Common.ConstantHandler;
using CashCanvas.Core.Beans;
using CashCanvas.Core.Beans.Enums;
using OfficeOpenXml;
using System.Drawing;
using OfficeOpenXml.Drawing;
using System.Text;
using OfficeOpenXml.Style;
using CsvHelper;
using System.Globalization;
using CashCanvas.Core.DTOs;
using CashCanvas.Data.Models;

/// <summary>
/// Service class for managing transactions, including CRUD operations, export/import, and helper functions.
/// </summary>
namespace CashCanvas.Services.Services
{
    public class TransactionService(IUnitOfWork unitOfWork, ICategoryService categoryService) : ITransactionService
    {
        private readonly IUnitOfWork _unitOfWork = unitOfWork;
        private readonly ICategoryService _categoryService = categoryService;

        #region Interface Implementation

        /// <summary>
        /// Returns a list of transactions for a given user from the last 30 days or continued transactions.
        /// </summary>
        public async Task<List<TransactionDTO>> GetTransactionListAsync(Guid userId)
        {
            try
            {
                IEnumerable<Transaction> transactions = await _unitOfWork.Transactions.GetListAsync(
                    t => (t.IsContinued ||
                         (!t.IsContinued && t.ModifiedAt >= DateTime.UtcNow.AddDays(-30)))
                         && t.UserId == userId,
                    q => q.Include(x => x.Category));

                List<TransactionDTO> result = [.. transactions
                    .Select(t => new TransactionDTO()
                    {
                        TransactionId = t.TransactionId,
                        Amount = t.Amount,
                        TransactionType = t.TransactionType,
                        PaymentMethod = Enum.TryParse<PaymentMethod>(t.PaymentMethod, true, out PaymentMethod paymentMethod) ? paymentMethod : PaymentMethod.Unknown,
                        Description = t.Description ?? string.Empty,
                        CategoryId = t.CategoryId,
                        CategoryName = t.Category.CategoryName,
                        CreatedAt = t.CreatedAt,
                        TransactionDate = t.TransactionDate,
                        IsContinued = t.IsContinued
                    })
                    .OrderByDescending(t => t.CreatedAt)];

                return result;
            }
            catch (Exception ex)
            {
                throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.TRANSACTION_LIST), ex);
            }
        }

        /// <summary>
        /// Returns a list of categories for a given user.
        /// </summary>
        public async Task<List<CategoryDTO>> GetCategoryListAsync(Guid userId)
            => await _categoryService.GetCategoryListAsync(userId);

        /// <summary>
        /// Returns a transaction by its ID.
        /// </summary>
        public async Task<TransactionDTO> GetTransactionByIdAsync(Guid transactionId)
        {
            try
            {
                Transaction? transaction = await _unitOfWork.Transactions.GetFirstOrDefaultAsync(
                    t => t.TransactionId == transactionId && t.IsContinued,
                    q => q.Include(x => x.Category)) ?? throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.TRANSACTION));

                List<CategoryDTO> categories = await GetCategoryListAsync(transaction.UserId);

                return new TransactionDTO()
                {
                    TransactionId = transaction.TransactionId,
                    Amount = transaction.Amount,
                    TransactionType = transaction.TransactionType,
                    PaymentMethod = Enum.TryParse<PaymentMethod>(transaction.PaymentMethod, true, out PaymentMethod paymentMethod) ? paymentMethod : PaymentMethod.Unknown,
                    Description = transaction.Description ?? string.Empty,
                    CategoryId = transaction.CategoryId,
                    CategoryName = transaction.Category.CategoryName,
                    CreatedAt = transaction.CreatedAt,
                    TransactionDate = transaction.TransactionDate,
                    IsContinued = transaction.IsContinued,
                    Categories = categories
                };
            }
            catch (Exception ex)
            {
                throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.TRANSACTION_LIST), ex);
            }
        }

        /// <summary>
        /// Adds a new transaction for a user.
        /// </summary>
        public async Task<ResponseResult<List<CategoryDTO>>> AddTransactionAsync(TransactionDTO TransactionDTO)
        {
            try
            {
                ResponseResult<List<CategoryDTO>> response = new();
                Transaction transaction = new()
                {
                    TransactionId = Guid.NewGuid(),
                    UserId = TransactionDTO.UserId,
                    Amount = TransactionDTO.Amount,
                    TransactionType = TransactionDTO.TransactionType,
                    PaymentMethod = TransactionDTO.PaymentMethod.ToString(),
                    Description = TransactionDTO.Description,
                    CategoryId = TransactionDTO.CategoryId,
                    CreatedAt = DateTime.UtcNow,
                    IsContinued = TransactionDTO.IsContinued,
                    TransactionDate = DateTime.SpecifyKind(TransactionDTO.TransactionDate, DateTimeKind.Local).ToUniversalTime()
                };

                await _unitOfWork.Transactions.AddAsync(transaction);

                int result = await _unitOfWork.CompleteAsync();
                if (result > 0)
                {
                    // await _notificationService.SyncTransactionAffectingBudgetNotificationsAsync(transaction.UserId, transaction);
                    response.Status = ResponseStatus.Success;
                    response.Message = MessageHelper.GetSuccessMessage(OperationType.Read, Constants.TRANSACTION);
                    response.Data = await GetCategoryListAsync(TransactionDTO.UserId);
                }
                else
                {
                    response.Status = ResponseStatus.Error;
                    response.Message = MessageHelper.GetErrorMessage(OperationType.Add, Constants.TRANSACTION);
                    response.Data = await GetCategoryListAsync(TransactionDTO.UserId);
                }
                return response;
            }
            catch (Exception ex)
            {
                throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.TRANSACTION_LIST), ex);
            }
        }

        /// <summary>
        /// Exports transactions to a CSV file for the last 3 months.
        /// </summary>
        public async Task<byte[]> ExportTransactionsToCsv(Guid userID)
        {
            List<Transaction> transactionsData = await _unitOfWork.Transactions.GetListAsync(
                t => t.IsContinued &&
                    t.UserId == userID &&
                    t.TransactionDate >= DateTime.UtcNow.AddMonths(-3),
                q => q.Include(x => x.Category)
            );

            using MemoryStream ms = new();
            using StreamWriter sw = new(ms, Encoding.UTF8, leaveOpen: true);
            using CsvWriter csv = new(sw, CultureInfo.InvariantCulture);

            sw.WriteLine("Cash Canvas");
            sw.WriteLine("Expense tracker system");
            sw.WriteLine($"Export Date: {DateTime.Now:dd-MM-yy HH:mm}");
            sw.WriteLine();

            csv.WriteField("Sr.No");
            csv.WriteField("CategoryName");
            csv.WriteField("Amount");
            csv.WriteField("Date");
            csv.WriteField("Description");
            csv.WriteField("Type");
            csv.WriteField("PaymentMethod");
            csv.NextRecord();

            for (int i = 0; i < transactionsData.Count; i++)
            {
                Transaction t = transactionsData[i];
                csv.WriteField(i + 1);
                csv.WriteField(t.Category.CategoryName);
                csv.WriteField(t.Amount);
                csv.WriteField(t.TransactionDate.ToString("dd-MM-yy"));
                csv.WriteField(t.Description);
                csv.WriteField(t.TransactionType);
                csv.WriteField(t.PaymentMethod);
                csv.NextRecord();
            }

            sw.WriteLine();
            sw.WriteLine("Note :- This is a report of transactions of the last 3 months.");
            sw.Flush();

            return ms.ToArray();
        }

        /// <summary>
        /// Exports transactions to an Excel file for the last 3 months.
        /// </summary>
        public async Task<byte[]> ExportTransactionsToExcel(Guid userID)
        {
            List<Transaction> transactionsData = await _unitOfWork.Transactions.GetListAsync(
                t => t.IsContinued &&
                     t.UserId == userID &&
                     t.TransactionDate >= DateTime.UtcNow.AddMonths(-3),
                q => q.Include(x => x.Category)
            );

            using ExcelPackage package = new();
            ExcelWorksheet worksheet = package.Workbook.Worksheets.Add("Transactions");

            SetupHeaderAndLogo(worksheet);
            AddTableHeader(worksheet);

            int dataStartRow = 8;
            AddTransactionDataRows(worksheet, transactionsData, dataStartRow);

            SetColumnWidths(worksheet);

            using MemoryStream stream = new();
            await package.SaveAsAsync(stream);
            return stream.ToArray();
        }

        /// <summary>
        /// Imports transactions from a CSV file, returns a report of success/failure.
        /// </summary>
        public async Task<ResponseResult<ImportReport>> ImportTransactionsFromCsvAsync(Stream csvStream, Guid userId)
        {
            List<Transaction> transactions = [];
            ImportReport report = new();
            using (StreamReader reader = new(csvStream))
            {
                string headerLine = await reader.ReadLineAsync() ?? throw new InvalidDataException("CSV file is empty.");
                string[] headers = ParseCsvLine(headerLine);
                ValidateCsvHeaders(headers);

                string? line;
                int rowNumber = 1;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    rowNumber++;
                    report.TotalRows++;

                    string[] fields = ParseCsvLine(line);
                    ImportReport.ImportError error = new() { RowNumber = rowNumber, RawRow = line };

                    // Check column count
                    if (fields.Length != headers.Length)
                    {
                        error.FieldErrors.Add($"Expected {headers.Length} columns but found {fields.Length}.");
                        report.Errors.Add(error);
                        continue;
                    }

                    (Transaction transaction, List<string> fieldErrors) = await TryCreateTransactionFromCsvRowAsync(fields, userId, rowNumber);
                    if (fieldErrors.Count != 0)
                    {
                        error.FieldErrors.AddRange(fieldErrors);
                        report.Errors.Add(error);
                        continue;
                    }

                    transactions.Add(transaction!);
                    report.SuccessCount++;
                }
            }

            if (transactions.Any())
                await AddTransactionsToDatabaseAsync(transactions);

            report.ErrorCount = report.Errors.Count;
            report.ExcelOfDirtyData = CreateImportErrorsExcel(report.Errors);
            return new ResponseResult<ImportReport>
            {
                Data = report,
                Status = report.Errors.Count != 0 ? ResponseStatus.Error : ResponseStatus.Success,
                Message = report.Errors.Count != 0
                    ? $"Imported {report.SuccessCount} transactions, {report.ErrorCount} rows Error. See errors."
                    : $"Successfully imported {report.SuccessCount} transactions."
            };
        }

        /// <summary>
        /// Updates a transaction.
        /// </summary>
        public async Task<ResponseResult<bool>> UpdateTransactionAsync(TransactionDTO TransactionDTO)
        {
            try
            {
                ResponseResult<bool> response = new();
                Transaction? transaction = await _unitOfWork.Transactions.GetFirstOrDefaultAsync(t => t.TransactionId == TransactionDTO.TransactionId);
                if (transaction == null)
                {
                    response.Status = ResponseStatus.Error;
                    response.Message = MessageHelper.GetErrorMessage(OperationType.Read, Constants.TRANSACTION);
                    response.Data = false;
                    return response;
                }
                transaction.Amount = TransactionDTO.Amount;
                transaction.TransactionType = TransactionDTO.TransactionType;
                transaction.PaymentMethod = TransactionDTO.PaymentMethod.ToString();
                transaction.Description = TransactionDTO.Description;
                transaction.CategoryId = TransactionDTO.CategoryId;
                transaction.IsContinued = TransactionDTO.IsContinued;
                transaction.ModifiedAt = DateTime.UtcNow;
                transaction.TransactionDate = DateTime.SpecifyKind(TransactionDTO.TransactionDate, DateTimeKind.Local).ToUniversalTime();

                _unitOfWork.Transactions.Update(transaction);

                int result = await _unitOfWork.CompleteAsync();
                if (result > 0)
                {
                    // await _notificationService.SyncTransactionAffectingBudgetNotificationsAsync(transaction.UserId, transaction);
                    response.Status = ResponseStatus.Success;
                    response.Message = MessageHelper.GetSuccessMessage(OperationType.Update, Constants.TRANSACTION);
                    response.Data = true;
                }
                else
                {
                    response.Status = ResponseStatus.Error;
                    response.Message = MessageHelper.GetErrorMessage(OperationType.Update, Constants.TRANSACTION);
                    response.Data = false;
                }
                return response;

            }
            catch (Exception ex)
            {
                throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.TRANSACTION_LIST), ex);
            }
        }

        /// <summary>
        /// Soft deletes a transaction by marking it as not continued.
        /// </summary>
        public async Task<ResponseResult<bool>> DeleteTransactionAsync(Guid transactionId)
        {
            try
            {
                ResponseResult<bool> response = new();
                Transaction? transaction = await _unitOfWork.Transactions.GetFirstOrDefaultAsync(t => t.TransactionId == transactionId);
                if (transaction == null)
                {
                    response.Status = ResponseStatus.Error;
                    response.Message = MessageHelper.GetErrorMessage(OperationType.Read, Constants.TRANSACTION);
                    response.Data = false;
                    return response;
                }
                transaction.IsContinued = false;
                transaction.ModifiedAt = DateTime.UtcNow;
                _unitOfWork.Transactions.Update(transaction);

                int result = await _unitOfWork.CompleteAsync();
                if (result > 0)
                {
                    // await _notificationService.SyncTransactionAffectingBudgetNotificationsAsync(transaction.UserId, transaction);
                    response.Status = ResponseStatus.Success;
                    response.Message = MessageHelper.GetSuccessMessage(OperationType.Delete, Constants.TRANSACTION);
                    response.Data = true;
                }
                else
                {
                    response.Status = ResponseStatus.Error;
                    response.Message = MessageHelper.GetErrorMessage(OperationType.Delete, Constants.TRANSACTION);
                    response.Data = false;
                }
                return response;

            }
            catch (Exception ex)
            {
                throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.TRANSACTION_LIST), ex);
            }
        }

        /// <summary>
        /// Gets transactions for export (last 3 months).
        /// </summary>
        public async Task<List<TransactionExportDTO>> GetExortTransactionAsync(Guid userId)
        {
            try
            {
                IEnumerable<Transaction> transactions = await _unitOfWork.Transactions.GetListAsync(
                    t => t.IsContinued &&
                         t.ModifiedAt >= DateTime.UtcNow.AddMonths(-3) &&
                         t.UserId == userId,
                    q => q.Include(x => x.Category));
                List<TransactionExportDTO> result = [.. transactions
                    .Select(t => new TransactionExportDTO()
                    {
                        Amount = t.Amount,
                        TransactionType = t.TransactionType,
                        PaymentMethod = t.PaymentMethod.ToString(),
                        Description = t.Description ?? string.Empty,
                        CategoryName = t.Category.CategoryName,
                        CreatedAt = t.CreatedAt,
                        TransactionDate = t.TransactionDate,
                    })];
                return result;
            }
            catch (Exception ex)
            {
                throw new Exception(MessageHelper.GetErrorMessage(OperationType.Read, Constants.TRANSACTION_LIST), ex);
            }
        }

        /// <summary>
        /// (Legacy) Imports transactions from a CSV (no report, just success/fail).
        /// </summary>
        public async Task<ResponseResult<bool>> importTransactionsFromCsvAsync(Stream csvStream, Guid userId)
        {
            List<Transaction> transactions = [];
            ResponseResult<bool> response;
            using (StreamReader reader = new(csvStream))
            {
                string headerLine = await reader.ReadLineAsync() ?? throw new InvalidDataException("CSV file is empty.");
                string[] headers = ParseCsvLine(headerLine);
                ValidateCsvHeaders(headers);

                string? line;
                int rowNumber = 1;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    rowNumber++;
                    string[] fields = ParseCsvLine(line);

                    if (fields.Length != headers.Length)
                        throw new InvalidDataException($"Row {rowNumber}: Expected {headers.Length} columns but found {fields.Length}.");

                    Transaction transaction = await CreateTransactionFromCsvRowAsync(fields, userId, rowNumber);
                    transactions.Add(transaction);
                }
            }

            response = await AddTransactionsToDatabaseAsync(transactions);
            return response;
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Parses a CSV line into fields.
        /// </summary>
        private static string[] ParseCsvLine(string line) =>
            [.. line.Split(',').Select(field => field.Trim())];

        /// <summary>
        /// Validates CSV headers against expected names/order.
        /// </summary>
        private static void ValidateCsvHeaders(string[] headers)
        {
            string[] requiredHeaders = ["CategoryName", "Amount", "TransactionType", "PaymentMethod", "Description", "TransactionDate"];
            for (int i = 0; i < requiredHeaders.Length; i++)
            {
                if (!headers[i].Equals(requiredHeaders[i], StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"Missing or invalid column: {requiredHeaders[i]} at position {i + 1}");
            }
        }

        /// <summary>
        /// Creates a Transaction from a CSV row, throws on error.
        /// </summary>
        private async Task<Transaction> CreateTransactionFromCsvRowAsync(string[] fields, Guid userId, int rowNumber)
        {
            try
            {
                string categoryName = fields[0];
                decimal amount = decimal.Parse(fields[1]);
                string transactionType = fields[2];
                string paymentMethodStr = fields[3];
                string description = fields[4];
                DateTime transactionDate = DateTime.Parse(fields[5]);

                PaymentMethod paymentMethod = ParsePaymentMethod(paymentMethodStr, rowNumber);

                Category category = await GetOrCreateCategoryAsync(categoryName, transactionType, userId);

                Transaction transaction = new()
                {
                    UserId = userId,
                    Amount = amount,
                    TransactionType = transactionType,
                    PaymentMethod = paymentMethod.ToString(),
                    Description = description,
                    CategoryId = category.CategoryId,
                    CreatedAt = DateTime.UtcNow,
                    TransactionDate = transactionDate.ToUniversalTime(),
                    IsContinued = true
                };
                return transaction;
            }
            catch (Exception ex)
            {
                throw new InvalidDataException($"Invalid data at row {rowNumber}: {ex.Message}");
            }
        }

        /// <summary>
        /// Tries to create a Transaction from a CSV row, returns errors if any.
        /// </summary>
        private async Task<(Transaction? transaction, List<string> errors)> TryCreateTransactionFromCsvRowAsync(
            string[] fields, Guid userId, int rowNumber)
        {
            List<string> errors = [];
            Transaction? transaction;

            string categoryName = fields[0];
            if (string.IsNullOrWhiteSpace(categoryName))
                errors.Add("CategoryName is empty.");

            if (!decimal.TryParse(fields[1], out decimal amount))
                errors.Add("Amount is not a valid decimal.");

            string transactionType = fields[2];
            if (string.IsNullOrWhiteSpace(transactionType))
                errors.Add("TransactionType is empty.");
            if (!(transactionType == "Expense" || transactionType == "Income"))
                errors.Add("Transaction Type is either Expense or Income.");

            string paymentMethodStr = fields[3];
            PaymentMethod paymentMethod = PaymentMethod.Unknown;
            try
            {
                paymentMethod = ParsePaymentMethod(paymentMethodStr, rowNumber);
            }
            catch (Exception ex)
            {
                errors.Add($"PaymentMethod error: {ex.Message}");
            }

            string description = fields[4];

            if (!DateTime.TryParse(fields[5], out DateTime transactionDate))
                errors.Add("TransactionDate is not a valid date.");

            if (errors.Count != 0)
                return (null, errors);

            Category category = await GetOrCreateCategoryAsync(categoryName, transactionType, userId);

            transaction = new Transaction
            {
                UserId = userId,
                Amount = amount,
                TransactionType = transactionType,
                PaymentMethod = paymentMethod.ToString(),
                Description = description,
                CategoryId = category.CategoryId,
                CreatedAt = DateTime.UtcNow,
                TransactionDate = transactionDate.ToUniversalTime(),
                IsContinued = true
            };

            return (transaction, errors);
        }

        /// <summary>
        /// Parses the payment method from CSV, throws if invalid.
        /// </summary>
        private static PaymentMethod ParsePaymentMethod(string value, int rowNumber)
        {
            if (Enum.TryParse<PaymentMethod>(value, true, out PaymentMethod paymentMethod))
                return paymentMethod;
            throw new InvalidDataException($"Invalid PaymentMethod '{value}' at row {rowNumber}.");
        }

        /// <summary>
        /// Gets or creates a category by name and type for a user.
        /// </summary>
        private async Task<Category> GetOrCreateCategoryAsync(string categoryName, string type, Guid userId)
        {
            Category? category = await _unitOfWork.Categories
                .GetFirstOrDefaultAsync(c => c.CategoryName == categoryName && c.UserId == userId);

            if (category != null)
                return category;

            category = new Category
            {
                CategoryId = Guid.NewGuid(),
                UserId = userId,
                CategoryName = categoryName,
                Type = type,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _unitOfWork.Categories.AddAsync(category);
            await _unitOfWork.CompleteAsync();

            return category;
        }

        /// <summary>
        /// Adds a list of transactions to DB.
        /// </summary>
        private async Task<ResponseResult<bool>> AddTransactionsToDatabaseAsync(List<Transaction> transactions)
        {
            try
            {
                ResponseResult<bool> response = new();
                foreach (Transaction transaction in transactions)
                {
                    await _unitOfWork.Transactions.AddAsync(transaction);
                }
                int result = await _unitOfWork.CompleteAsync();
                if (result > 0)
                {
                    response.Message = Constants.IMPORT_FILE_GENERATION_SUCCESS;
                    response.Status = ResponseStatus.Success;
                }
                else
                {
                    response.Message = Constants.IMPORT_FILE_GENERATION_ERROR;
                    response.Status = ResponseStatus.Error;
                }
                return response;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                throw;
            }
        }

        /// <summary>
        /// Generates an Excel file for CSV import errors.
        /// </summary>
        private static byte[] CreateImportErrorsExcel(List<ImportReport.ImportError> errors)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using ExcelPackage package = new();
            ExcelWorksheet ws = package.Workbook.Worksheets.Add("Import Errors");

            string[] headers = ["RowNumber", "Category", "Amount", "Type", "PaymentMethod", "Description", "TransactionDate", "FieldErrors"];
            AddHeaderRow(ws, headers);

            int rowIdx = 2;
            foreach (ImportReport.ImportError err in errors)
            {
                AddErrorRow(ws, rowIdx, err, headers.Length);
                rowIdx++;
            }

            FinalizeSheet(ws, headers.Length);

            return package.GetAsByteArray();
        }

        private static void AddHeaderRow(ExcelWorksheet ws, string[] headers)
        {
            for (int i = 0; i < headers.Length; i++)
            {
                ExcelRange cell = ws.Cells[1, i + 1];
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                cell.Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, Color.Black);
            }
        }

        private static void AddErrorRow(ExcelWorksheet ws, int rowIdx, ImportReport.ImportError err, int totalColumns)
        {
            string[] fields = err.RawRow.Split(',');
            while (fields.Length < 6) fields = [.. fields, ""];

            ws.Cells[rowIdx, 1].Value = err.RowNumber;
            ws.Cells[rowIdx, 2].Value = fields[0];
            ws.Cells[rowIdx, 3].Value = fields[1];
            ws.Cells[rowIdx, 4].Value = fields[2];
            ws.Cells[rowIdx, 5].Value = fields[3];
            ws.Cells[rowIdx, 6].Value = fields[4];
            ws.Cells[rowIdx, 7].Value = fields[5];

            SetFieldErrorsCell(ws, rowIdx, err.FieldErrors);

            // Center data and add borders for all other cells in the row
            for (int col = 1; col <= totalColumns; col++)
            {
                ExcelRange cell = ws.Cells[rowIdx, col];
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, Color.Black);
            }

            HighlightDirtyFields(ws, rowIdx, err.FieldErrors);
        }

        private static void SetFieldErrorsCell(ExcelWorksheet ws, int rowIdx, List<string> fieldErrors)
        {
            ExcelRange cell = ws.Cells[rowIdx, 8];
            cell.Value = string.Join(Environment.NewLine, fieldErrors.Select(e => "• " + e));
            cell.Style.WrapText = true;
            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            cell.Style.Indent = 1;
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, Color.Black);
        }

        private static void HighlightDirtyFields(ExcelWorksheet ws, int rowIdx, List<string> fieldErrors)
        {
            foreach (string fe in fieldErrors)
            {
                if (fe.Contains("CategoryName", StringComparison.OrdinalIgnoreCase))
                    HighlightCell(ws, rowIdx, 2);
                if (fe.Contains("Amount", StringComparison.OrdinalIgnoreCase))
                    HighlightCell(ws, rowIdx, 3);
                if (fe.Contains("TransactionType", StringComparison.OrdinalIgnoreCase) || fe.Contains("Type", StringComparison.OrdinalIgnoreCase))
                    HighlightCell(ws, rowIdx, 4);
                if (fe.Contains("PaymentMethod", StringComparison.OrdinalIgnoreCase))
                    HighlightCell(ws, rowIdx, 5);
                if (fe.Contains("Description", StringComparison.OrdinalIgnoreCase))
                    HighlightCell(ws, rowIdx, 6);
                if (fe.Contains("TransactionDate", StringComparison.OrdinalIgnoreCase) || fe.Contains("Date", StringComparison.OrdinalIgnoreCase))
                    HighlightCell(ws, rowIdx, 7);
            }
        }

        private static void HighlightCell(ExcelWorksheet ws, int row, int col)
        {
            ExcelRange cell = ws.Cells[row, col];
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(Color.LightPink);
        }

        private static void FinalizeSheet(ExcelWorksheet ws, int totalColumns)
        {
            ws.Cells[ws.Dimension.Address].AutoFitColumns();
            ws.Column(8).Width = Math.Max(ws.Column(8).Width, 60); // FieldErrors column wider
            ws.Cells[1, 1, 1, totalColumns].AutoFilter = true;
            ws.View.FreezePanes(2, 1);
        }

        /// <summary>
        /// Sets up the Excel header and logo for the export.
        /// </summary>
        private static void SetupHeaderAndLogo(ExcelWorksheet worksheet)
        {
            worksheet.Cells["E2:F5"].Merge = true;
            worksheet.Column(5).Width = 32;
            worksheet.Column(6).Width = 16;
            for (int i = 2; i <= 5; i++)
                worksheet.Row(i).Height = 30;

            string logoPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "assets", "images", "Logo_for_Cash_Canvas.png");
            if (File.Exists(logoPath))
            {
                FileInfo logoImage = new(logoPath);
                ExcelPicture picture = worksheet.Drawings.AddPicture("Logo", logoImage);

                double totalWidth = (worksheet.Column(5).Width + worksheet.Column(6).Width) * 7.5;
                double totalHeight = 0;
                for (int i = 2; i <= 5; i++)
                    totalHeight += worksheet.Row(i).Height * 1.33;
                int logoWidth = (int)(totalWidth * 0.9);
                int logoHeight = (int)(totalHeight * 0.9);
                int offsetX = (int)((totalWidth - logoWidth) / 2);
                int offsetY = (int)((totalHeight - logoHeight) / 2);
                picture.SetSize(logoWidth, logoHeight);
                picture.SetPosition(1, offsetY, 4, offsetX);
                picture.EditAs = OfficeOpenXml.Drawing.eEditAs.OneCell;
            }

            worksheet.Cells["A2:D2"].Merge = true;
            worksheet.Cells["A2"].Value = "Cash Canvas";
            worksheet.Cells["A2"].Style.Font.Size = 22;
            worksheet.Cells["A2"].Style.Font.Bold = true;
            worksheet.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;
            worksheet.Row(2).Height = 32;

            worksheet.Cells["A3:D3"].Merge = true;
            worksheet.Cells["A3"].Value = "Expense tracker system";
            worksheet.Cells["A3"].Style.Font.Size = 14;
            worksheet.Cells["A3"].Style.Font.Bold = true;
            worksheet.Cells["A3"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;

            worksheet.Cells["A4:D4"].Merge = true;
            worksheet.Cells["A4"].Value = $"Export Date: {DateTime.Now:dd-MM-yy HH:mm}";
            worksheet.Cells["A4"].Style.Font.Italic = true;
            worksheet.Cells["A4"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;

            worksheet.Cells["A5:D5"].Merge = true;
            worksheet.Cells["A5"].Value = "This is a report of transactions of the last 3 months.";
            worksheet.Cells["A5"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Left;

            worksheet.Row(6).Height = 10;
        }

        /// <summary>
        /// Adds table header row to Excel sheet.
        /// </summary>
        private static void AddTableHeader(ExcelWorksheet worksheet)
        {
            int headerRow = 7;
            string[] headers = { "Sr.No", "Category Name", "Amount", "Date", "Description", "Type" };
            int colCount = headers.Length;

            for (int i = 0; i < colCount; i++)
            {
                ExcelRange cell = worksheet.Cells[headerRow, i + 1];
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Font.Size = 12;
                cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(220, 230, 241));
                cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                cell.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                cell.Style.WrapText = true;
            }
            worksheet.Row(headerRow).Height = 25;
        }

        /// <summary>
        /// Adds transaction data rows to Excel.
        /// </summary>
        private static void AddTransactionDataRows(ExcelWorksheet worksheet, List<Transaction> transactionsData, int startRow)
        {
            int headerRow = startRow - 1;
            int colCount = 6;
            int row = startRow;
            foreach (Transaction transaction in transactionsData)
            {
                worksheet.Cells[row, 1].Value = row - headerRow;
                worksheet.Cells[row, 2].Value = transaction.Category.CategoryName;
                worksheet.Cells[row, 3].Value = transaction.Amount;
                worksheet.Cells[row, 4].Value = transaction.TransactionDate;
                worksheet.Cells[row, 4].Style.Numberformat.Format = "dd-MM-yy";
                worksheet.Cells[row, 5].Value = transaction.Description;
                worksheet.Cells[row, 6].Value = transaction.TransactionType.ToString();

                Color color = transaction.TransactionType.ToLower() == "income"
                    ? Color.FromArgb(198, 239, 206)
                    : Color.FromArgb(255, 199, 206);
                worksheet.Cells[row, 3].Style.Fill.PatternType = ExcelFillStyle.Solid;
                worksheet.Cells[row, 3].Style.Fill.BackgroundColor.SetColor(color);

                for (int col = 1; col <= colCount; col++)
                {
                    ExcelRange cell = worksheet.Cells[row, col];
                    cell.Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    cell.Style.Border.Left.Style = ExcelBorderStyle.Thin;
                    cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                    cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    cell.Style.HorizontalAlignment = (col == 1 || col == 3 || col == 4)
                        ? ExcelHorizontalAlignment.Center
                        : ExcelHorizontalAlignment.Left;
                    cell.Style.WrapText = true;
                    cell.Style.Font.Size = 11;
                }
                worksheet.Row(row).Height = 22;
                row++;
            }
            worksheet.Cells[headerRow, 1, row - 1, colCount].AutoFilter = true;
            worksheet.Row(row).Height = 18;
        }

        /// <summary>
        /// Sets column widths for Excel export.
        /// </summary>
        private static void SetColumnWidths(ExcelWorksheet worksheet)
        {
            int[] columnWidths = { 9, 22, 14, 15, 44, 13 };
            for (int i = 0; i < columnWidths.Length; i++)
                worksheet.Column(i + 1).Width = columnWidths[i];
        }

        #endregion
    }
}