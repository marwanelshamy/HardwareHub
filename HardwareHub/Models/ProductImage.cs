using System.ComponentModel.DataAnnotations;

namespace HardwareHub.Models
{
    public class ProductImage
    {
        public int Id { get; set; }

        [Required]
        public string Url { get; set; } = string.Empty;

        public bool IsMain { get; set; }
        public int SortOrder { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }
    }
}