using System.ComponentModel.DataAnnotations;

namespace HardwareHub.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        // Snapshot of the product at purchase time
        [Required, StringLength(200)]
        public string ProductNameEn { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string ProductNameAr { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string Sku { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }
    }
}