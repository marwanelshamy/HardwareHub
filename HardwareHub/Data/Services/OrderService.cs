using HardwareHub.Models;
using HardwareHub.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace HardwareHub.Data.Services
{
    public class OrderService : IOrderService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<OrderService> _logger;

        public OrderService(AppDbContext context, ILogger<OrderService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<PlaceOrderResult> PlaceOrderAsync(
            int cartId, string? userId, string language, CheckoutViewModel model)
        {
            var cart = await _context.Carts
                .Include(c => c.Items).ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(c => c.Id == cartId);

            if (cart == null || !cart.Items.Any())
                return Fail("Your cart is empty.");

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 1. Deduct stock atomically. Zero rows affected means not enough stock.
                foreach (var item in cart.Items)
                {
                    if (item.Product == null || !item.Product.IsActive)
                    {
                        await transaction.RollbackAsync();
                        return Fail("One of the products is no longer available.");
                    }

                    var quantity = item.Quantity;
                    var affected = await _context.Products
                        .Where(p => p.Id == item.ProductId
                                 && p.IsActive
                                 && p.StockQuantity >= quantity)
                        .ExecuteUpdateAsync(s => s.SetProperty(
                            p => p.StockQuantity,
                            p => p.StockQuantity - quantity));

                    if (affected == 0)
                    {
                        await transaction.RollbackAsync();
                        return Fail($"Not enough stock for {item.Product.NameEn}.");
                    }
                }

                // 2. Build the order with a snapshot of names and prices
                var order = new Order
                {
                    // Temporary unique value (column is 30 chars); replaced by HH-yyyy-nnnnnn below in the same transaction
                    OrderNumber = "TMP-" + Guid.NewGuid().ToString("N")[..24],
                    UserId = userId,
                    CustomerName = model.CustomerName,
                    CustomerEmail = model.CustomerEmail,
                    Phone = model.Phone,
                    City = model.City,
                    Address = model.Address,
                    Notes = model.Notes,
                    Language = language,
                    CreatedAt = DateTime.UtcNow
                };

                foreach (var item in cart.Items)
                {
                    order.Items.Add(new OrderItem
                    {
                        ProductId = item.ProductId,
                        ProductNameEn = item.Product!.NameEn,
                        ProductNameAr = item.Product.NameAr,
                        Sku = item.Product.Sku,
                        Quantity = item.Quantity,
                        UnitPrice = item.Product.Price
                    });
                }

                order.TotalPrice = order.Items.Sum(i => i.Quantity * i.UnitPrice);

                // First point on the tracking timeline
                order.Events.Add(new OrderStatusEvent { Status = Models.Enums.OrderStatus.Pending, CreatedAt = order.CreatedAt });

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                // 3. Final readable order number, e.g. HH-2026-000123
                order.OrderNumber = $"HH-{order.CreatedAt.Year}-{order.Id:D6}";
                await _context.SaveChangesAsync();

                // 4. Empty the cart
                _context.CartItems.RemoveRange(cart.Items);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return new PlaceOrderResult { Success = true, Order = order };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to place order for cart {CartId}", cartId);
                return Fail("Something went wrong while placing your order. Please try again.");
            }
        }

        public async Task<Order?> GetByOrderNumberAsync(string orderNumber)
        {
            return await _context.Orders
                .Include(o => o.Items)
                .Include(o => o.Events)
                .AsSplitQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);
        }

        public async Task<List<Order>> GetUserOrdersAsync(string userId)
        {
            return await _context.Orders
                .Include(o => o.Items)
                .Include(o => o.Events)
                .AsSplitQuery()
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .AsNoTracking()
                .ToListAsync();
        }

        private static PlaceOrderResult Fail(string error)
        {
            return new PlaceOrderResult { Success = false, Error = error };
        }
    }
}