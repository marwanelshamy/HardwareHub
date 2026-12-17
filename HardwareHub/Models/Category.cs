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

        // Visual identity: which drawing family the parts use (board, ic, sensor, motor, ...)
        [StringLength(30)]
        public string Glyph { get; set; } = "module";

        // Reference-designator prefix printed on the parts, e.g. U, R, C, D, M
        [StringLength(4)]
        public string Designator { get; set; } = "U";

        public int SortOrder { get; set; }

        // Self-reference: Microcontrollers > ESP32 > Dev Boards
        public int? ParentCategoryId { get; set; }
        public Category? ParentCategory { get; set; }
        public ICollection<Category> Children { get; set; } = new List<Category>();

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}