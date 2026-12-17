using System.ComponentModel.DataAnnotations;

namespace HardwareHub.Models
{
    public class CartItem
    {
        public int Id { get; set; }

        [Range(1, 1000)]
        public int Quantity { get; set; } = 1;

        public int CartId { get; set; }
        public Cart? Cart { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }
    }
}