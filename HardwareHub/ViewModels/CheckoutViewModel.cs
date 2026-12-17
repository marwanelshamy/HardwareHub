using System.ComponentModel.DataAnnotations;

namespace HardwareHub.ViewModels
{
    public class CheckoutViewModel
    {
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
    }
}