using System.ComponentModel.DataAnnotations;
using HardwareHub.Models.Enums;

namespace HardwareHub.Models
{
    // One row per status change: the order's tracking timeline
    public class OrderStatusEvent
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        public OrderStatus Status { get; set; }

        // Optional note shown to the customer, e.g. "Courier: Bosta, tracking 123456"
        [StringLength(300)]
        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
