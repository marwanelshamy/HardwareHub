namespace HardwareHub.Models
{
    public class Cart
    {
        public int Id { get; set; }

        // Logged-in owner (null for guests)
        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }

        // Guest identifier stored in a cookie (null for logged-in users)
        public string? GuestToken { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
    }
}