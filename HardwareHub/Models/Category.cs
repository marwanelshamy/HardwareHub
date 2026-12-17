using System.ComponentModel.DataAnnotations;

namespace HardwareHub.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string NameAr { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string NameEn { get; set; } = string.Empty;

        [Required, StringLength(120)]
        public string Slug { get; set; } = string.Empty;

        public string? ImageUrl { get; set; }

        // Self-reference: Microcontrollers > ESP32 > Dev Boards
        public int? ParentCategoryId { get; set; }
        public Category? ParentCategory { get; set; }
        public ICollection<Category> Children { get; set; } = new List<Category>();

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}