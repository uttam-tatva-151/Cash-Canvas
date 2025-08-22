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
public class CategoryController(ICategoryService categoryService) : ControllerBase
{
    private readonly ICategoryService _categoryService = categoryService;

    // GET: api/Category
    [HttpGet]
    public async Task<ActionResult<List<CategoryDTO>>> GetCategories()
    {
        Guid userId = User.GetUserId();
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "User not found." });

        List<CategoryDTO> categories = await _categoryService.GetCategoryListAsync(userId);
        return Ok(categories);
    }

    // GET: api/Category/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryDTO>> GetCategoryById(Guid id)
    {
        Guid userId = User.GetUserId();
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "User not found." });

        CategoryDTO? category = await _categoryService.GetCategoryByIdAsync(id, userId);
        if (category == null)
            return NotFound(new { message = "Category not found." });

        return Ok(category);
    }

    // POST: api/Category
    [HttpPost]
    public async Task<ActionResult> AddCategory([FromBody] CategoryDTO category)
    {
        if (category == null)
            return BadRequest(new { message = "Invalid category data." });

        category.UserId = User.GetUserId();
        ResponseResult<bool> response = await _categoryService.AddCategoryAsync(category);
        return StatusCode(response.Status == Core.Beans.Enums.ResponseStatus.Success ? 201 : 400, response);
    }

    // PUT: api/Category/{id}
    [HttpPut("{id:guid}")]
    public async Task<ActionResult> UpdateCategory(Guid id, [FromBody] CategoryDTO category)
    {
        if (category == null || id != category.CategoryId)
            return BadRequest(new { message = "Invalid category data." });

        category.UserId = User.GetUserId();
        ResponseResult<bool> response = await _categoryService.UpdateCategoryAsync(category);
        return StatusCode(response.Status == Core.Beans.Enums.ResponseStatus.Success ? 200 : 400, response);
    }

    // DELETE: api/Category/{id}
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> DeleteCategory(Guid id)
    {
        Guid userId = User.GetUserId();
        if (userId == Guid.Empty)
            return Unauthorized(new { message = "User not found." });

        ResponseResult<bool> response = await _categoryService.DeleteCategoryAsync(id, userId);
        return StatusCode(response.Status == Core.Beans.Enums.ResponseStatus.Success ? 200 : 400, response);
    }
}