using CashCanvas.Core.DTOs;
using CashCanvas.Services.Interfaces;
using CashCanvas.Core.Beans;
using CashCanvas.Core.Beans.Enums;
using CashCanvas.WebApi.Middlewares;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CashCanvas.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BudgetController(IBudgetService budgetService) : ControllerBase
{
    private readonly IBudgetService _budgetService = budgetService;

    // GET: api/Budget
    [HttpGet]
    public async Task<ActionResult<List<BudgetDTO>>> GetBudgets()
    {
        Guid userId = User.GetUserId();
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "User not found." });

        List<BudgetDTO> budgets = await _budgetService.GetBudgetListAsync(userId);
        return Ok(budgets);
    }

    // POST: api/Budget
    [HttpPost]
    public async Task<ActionResult<ResponseResult<List<CategoryDTO>>>> AddBudget([FromBody] BudgetDTO newBudget)
    {
        if (newBudget == null)
            return BadRequest(new { message = "Invalid budget data." });

        newBudget.UserId = User.GetUserId();
        ResponseResult<List<CategoryDTO>> response = await _budgetService.AddBudgetAsync(newBudget);
        return StatusCode(response.Status == ResponseStatus.Success ? 201 : 400, response);
    }

    // GET: api/Budget/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BudgetDTO>> GetBudgetById(Guid id)
    {
        BudgetDTO? budget = await _budgetService.GetBudgetByIdAsync(id);
        if (budget == null)
            return NotFound(new { message = "Budget not found." });

        return Ok(budget);
    }

    // PUT: api/Budget/{id}
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ResponseResult<bool>>> UpdateBudget(Guid id, [FromBody] BudgetDTO budget)
    {
        if (budget == null || id != budget.BudgetId)
            return BadRequest(new { message = "Invalid budget data." });

        budget.UserId = User.GetUserId();
        ResponseResult<bool> response = await _budgetService.UpdateBudgetAsync(budget);
        return StatusCode(response.Status == ResponseStatus.Success ? 200 : 400, response);
    }

    // DELETE: api/Budget/{id}
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ResponseResult<bool>>> DeleteBudget(Guid id)
    {
        if (id == Guid.Empty)
            return BadRequest(new { message = "Invalid budget id." });

        ResponseResult<bool> response = await _budgetService.DeleteBudgetAsync(id);
        return StatusCode(response.Status == ResponseStatus.Success ? 200 : 400, response);
    }
}