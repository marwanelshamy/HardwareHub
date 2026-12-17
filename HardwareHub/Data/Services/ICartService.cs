using HardwareHub.Models;

namespace HardwareHub.Data.Services
{
    public interface ICartService
    {
        // Finds the cart of a logged-in user or a guest, or creates a new one
        Task<Cart> GetOrCreateCartAsync(string? userId, string? guestToken);

        // Returns the cart with its items and products, or null if none exists
        Task<Cart?> GetCartAsync(string? userId, string? guestToken);

        // Returns false if the product doesn't exist, is inactive, or stock is not enough
        Task<bool> AddItemAsync(int cartId, int productId, int quantity);

        // Returns false if the item or the stock is not available
        Task<bool> UpdateQuantityAsync(int cartId, int productId, int quantity);

        Task RemoveItemAsync(int cartId, int productId);

        Task ClearAsync(int cartId);

        // When a guest logs in, move their guest cart into their user cart
        Task MergeGuestCartAsync(string guestToken, string userId);
    }
}