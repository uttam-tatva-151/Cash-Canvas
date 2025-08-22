using System.ComponentModel.DataAnnotations;

namespace CashCanvas.Core.DTOs
{
    public class CategoryDTO
    {
        public Guid CategoryId { get; set; }
            public Guid UserId { get; set; } 

            [Required(ErrorMessage = "Category name is required.")]
            [MaxLength(50)]
            public string CategoryName { get; set; } = null!;

            [MaxLength(200)]
            public string? Description { get; set; }

            [Required(ErrorMessage = "Please select a category type.")]
            public CategoryType Type { get; set; } = CategoryType.Expense;

            public enum CategoryType
            {
                Income,
                Expense
            }
    }
}

