using CashCanvas.Core.Beans.Enums;

namespace CashCanvas.Core.DTOs;

public class BudgetDTO
{
    public Guid BudgetId { get; set; }
    public Guid UserId { get; set; }
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = null!;
    public decimal Amount { get; set; }
    public BudgetPeriod Period { get; set; } = BudgetPeriod.Monthly;
    public DateTime StartDate { get; set; } = DateTime.Now;
    public string? Notes { get; set; }
    public bool IsContinued { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public List<CategoryDTO> Categories { get; set; } = [];
}
