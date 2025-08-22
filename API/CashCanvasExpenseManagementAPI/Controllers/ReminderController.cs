using CashCanvas.Core.Beans;
using CashCanvas.Services.Interfaces;
using CashCanvas.WebApi.Middlewares;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CashCanvas.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ReminderController(IReminderService reminderService) : ControllerBase
{
    private readonly IReminderService _reminderService = reminderService;

    // POST: api/Reminder/set
    [HttpPost("set")]
    public async Task<IActionResult> SetReminder([FromBody] SetReminderRequest request)
    {
        if (request == null || request.BillId == Guid.Empty || request.Days <= 0)
            return BadRequest(new { message = "Invalid input." });

        Guid userId = User.GetUserId();
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "User not found." });

        ResponseResult<bool> response = await _reminderService.SetReminderAsync(request.BillId, request.Days, userId);
        return StatusCode(response.Status == Core.Beans.Enums.ResponseStatus.Success ? 200 : 400, response);
    }

    // PUT: api/Reminder/update
    [HttpPut("update")]
    public async Task<IActionResult> UpdateReminders([FromBody] UpdateReminderRequest request)
    {
        if (request == null || request.BillId == Guid.Empty)
            return BadRequest(new { message = "Invalid input." });

        ResponseResult<bool> response = await _reminderService.UpdateRemindersForBillAsync(request.BillId, request.DaysDelta);
        return StatusCode(response.Status == Core.Beans.Enums.ResponseStatus.Success ? 200 : 400, response);
    }

    // DELETE: api/Reminder/{billId}
    [HttpDelete("{billId:guid}")]
    public async Task<IActionResult> DeleteReminders(Guid billId)
    {
        if (billId == Guid.Empty)
            return BadRequest(new { message = "Invalid bill id." });

        ResponseResult<bool> response = await _reminderService.DeleteRemindersForBillAsync(billId);
        return StatusCode(response.Status == Core.Beans.Enums.ResponseStatus.Success ? 200 : 400, response);
    }
}

// Request DTOs
public class SetReminderRequest
{
    public Guid BillId { get; set; }
    public int Days { get; set; }
}

public class UpdateReminderRequest
{
    public Guid BillId { get; set; }
    public int DaysDelta { get; set; }
}