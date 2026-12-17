using HardwareHub.Models;
using Microsoft.EntityFrameworkCore;

namespace HardwareHub.Data.Services
{
    public class CartService : ICartService
    {
        private readonly AppDbContext _context;

        public CartService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Cart?> GetCartAsync(string? userId, string? guestToken)
        {
            if (userId == null && guestToken == null)
                return null;

            return await _context.Carts
                .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                        .ThenInclude(p => p!.Category)
                .FirstOrDefaultAsync(c => userId != null
                    ? c.UserId == userId
                    : c.GuestToken == guestToken);
        }

        public async Task<Cart> GetOrCreateCartAsync(string? userId, string? guestToken)
        {
            if (userId == null && guestToken == null)
                throw new ArgumentException("Either userId or guestToken is required.");

            var cart = await GetCartAsync(userId, guestToken);
            if (cart != null)
                return cart;

            cart = new Cart
            {
                UserId = userId,
                GuestToken = userId == null ? guestToken : null
            };

            _context.Carts.Add(cart);
            await _context.SaveChangesAsync();
            return cart;
        }

        public async Task<bool> AddItemAsync(int cartId, int productId, int quantity)
        {
            if (quantity <= 0)
                return false;

            var product = await _context.Products.FindAsync(productId);
            if (product == null || !product.IsActive)
                return false;

            var item = await _context.CartItems
                .FirstOrDefaultAsync(i => i.CartId == cartId && i.ProductId == productId);

            var newQuantity = (item?.Quantity ?? 0) + quantity;
            if (newQuantity > product.StockQuantity)
                return false;

            if (item == null)
            {
                _context.CartItems.Add(new CartItem
                {
                    CartId = cartId,
                    ProductId = productId,
                    Quantity = newQuantity
                });
            }
            else
            {
                item.Quantity = newQuantity;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateQuantityAsync(int cartId, int productId, int quantity)
        {
            var item = await _context.CartItems
                .Include(i => i.Product)
                .FirstOrDefaultAsync(i => i.CartId == cartId && i.ProductId == productId);

            if (item == null)
                return false;

            // Setting the quantity to zero or less removes the item
            if (quantity <= 0)
            {
                _context.CartItems.Remove(item);
                await _context.SaveChangesAsync();
                return true;
            }

            if (quantity > item.Product!.StockQuantity)
                return false;

            item.Quantity = quantity;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task RemoveItemAsync(int cartId, int productId)
        {
            var item = await _context.CartItems
                .FirstOrDefaultAsync(i => i.CartId == cartId && i.ProductId == productId);

            if (item != null)
            {
                _context.CartItems.Remove(item);
                await _context.SaveChangesAsync();
            }
        }

        public async Task ClearAsync(int cartId)
        {
            var items = await _context.CartItems
                .Where(i => i.CartId == cartId)
                .ToListAsync();

            _context.CartItems.RemoveRange(items);
            await _context.SaveChangesAsync();
        }

        public async Task MergeGuestCartAsync(string guestToken, string userId)
        {
            var guestCart = await _context.Carts
                .Include(c => c.Items).ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(c => c.GuestToken == guestToken);

            if (guestCart == null)
                return;

            var userCart = await _context.Carts
                .Include(c => c.Items).ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            // The user has no cart yet: the guest cart simply becomes theirs
            if (userCart == null)
            {
                guestCart.UserId = userId;
                guestCart.GuestToken = null;
                await _context.SaveChangesAsync();
                return;
            }

            // Otherwise move the items into the user's cart
            foreach (var guestItem in guestCart.Items.ToList())
            {
                var existing = userCart.Items
                    .FirstOrDefault(i => i.ProductId == guestItem.ProductId);

                if (existing != null)
                {
                    // Same product in both carts: add the quantities, capped by stock
                    existing.Quantity = Math.Min(
                        existing.Quantity + guestItem.Quantity,
                        guestItem.Product!.StockQuantity);
                }
                else
                {
                    guestItem.CartId = userCart.Id;
                }
            }

            _context.Carts.Remove(guestCart);
            await _context.SaveChangesAsync();
        }
    }
}