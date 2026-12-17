using System.ComponentModel.DataAnnotations;
using HardwareHub.Models.Enums;

namespace HardwareHub.Models
{
    public class Order
    {
        public int Id { get; set; }

        // Readable number shown to the customer, e.g. HH-2026-000123
        [Required, StringLength(30)]
        public string OrderNumber { get; set; } = string.Empty;

        // Logged-in owner (null for guest orders)
        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }

        // Customer details copied at order time
        [Required, StringLength(150)]
        public string CustomerName { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(200)]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required, Phone, StringLength(30)]
        public string Phone { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string City { get; set; } = string.Empty;

        [Required, StringLength(300)]
        public string Address { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Notes { get; set; }

        // "ar" or "en": the language of the confirmation email
        [Required, StringLength(5)]
        public string Language { get; set; } = "en";

        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

        public decimal TotalPrice { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Filled in by the admin when the order ships
        [StringLength(60)]
        public string? Courier { get; set; }

        [StringLength(60)]
        public string? TrackingNumber { get; set; }

        public ICollection<OrderStatusEvent> Events { get; set; } = new List<OrderStatusEvent>();

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    }
}