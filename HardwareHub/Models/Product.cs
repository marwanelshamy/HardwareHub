using System.ComponentModel.DataAnnotations;

namespace HardwareHub.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string NameAr { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string NameEn { get; set; } = string.Empty;

        [Required, StringLength(220)]
        public string Slug { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string Sku { get; set; } = string.Empty;

        public string? DescriptionAr { get; set; }
        public string? DescriptionEn { get; set; }

        [Range(0, 1000000)]
        public decimal Price { get; set; }

        // The price before a discount ("was"). Null or not above Price means no discount.
        [Range(0, 1000000)]
        public decimal? OldPrice { get; set; }

        [Range(0, int.MaxValue)]
        public int StockQuantity { get; set; }

        public int LowStockThreshold { get; set; } = 5;

        public bool IsActive { get; set; } = true;

        public string? DatasheetUrl { get; set; }
        public string? PinoutImageUrl { get; set; }

        // Key/value technical specs stored as JSON, e.g. {"Voltage":"3.3V","Pins":"38"}
        public string? SpecsJson { get; set; }

        public bool IsFeatured { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Relationships
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        public int BrandId { get; set; }
        public Brand? Brand { get; set; }
        public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    }
}