using HardwareHub.Helpers;
using HardwareHub.Models;
using HardwareHub.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace HardwareHub.Data.Services
{
    public class DashboardStats
    {
        public int OrdersToday { get; set; }
        public int PendingOrders { get; set; }
        public decimal RevenueThisMonth { get; set; }
        public int ProductCount { get; set; }
        public List<Product> LowStock { get; set; } = new();
        public List<Order> RecentOrders { get; set; } = new();
    }

    public class StatusChangeResult
    {
        public bool Success { get; set; }
        public string? Error { get; set; }
        public bool EmailSent { get; set; }
    }

    public interface IAdminService
    {
        Task<DashboardStats> GetDashboardAsync();
        Task<List<Order>> GetOrdersAsync(OrderStatus? status);
        Task<Order?> GetOrderAsync(int id);
        Task<StatusChangeResult> ChangeStatusAsync(int orderId, OrderStatus newStatus, string? courier, string? trackingNumber, string? note, string trackUrl);
        Task<List<Product>> GetProductsAsync(string? q);
        Task<bool> UpdateProductAsync(int id, decimal price, decimal? oldPrice, int stock, bool isActive, bool isFeatured);
    }

    public class AdminService : IAdminService
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _email;
        private readonly ILogger<AdminService> _logger;

        public AdminService(AppDbContext context, IEmailService email, ILogger<AdminService> logger)
        {
            _context = context;
            _email = email;
            _logger = logger;
        }

        // Which moves are allowed from each status
        public static IReadOnlyList<OrderStatus> NextStatuses(OrderStatus s) => s switch
        {
            OrderStatus.Pending => new[] { OrderStatus.Confirmed, OrderStatus.Cancelled },
            OrderStatus.Confirmed => new[] { OrderStatus.Shipped, OrderStatus.Cancelled },
            OrderStatus.Shipped => new[] { OrderStatus.Delivered },
            _ => Array.Empty<OrderStatus>()
        };

        public async Task<DashboardStats> GetDashboardAsync()
        {
            var today = DateTime.UtcNow.Date;
            var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            return new DashboardStats
            {
                OrdersToday = await _context.Orders.CountAsync(o => o.CreatedAt >= today),
                PendingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
                RevenueThisMonth = await _context.Orders
                    .Where(o => o.CreatedAt >= monthStart && o.Status != OrderStatus.Cancelled)
                    .SumAsync(o => (decimal?)o.TotalPrice) ?? 0,
                ProductCount = await _context.Products.CountAsync(p => p.IsActive),
                LowStock = await _context.Products.AsNoTracking().Include(p => p.Category)
                    .Where(p => p.IsActive && p.StockQuantity <= p.LowStockThreshold)
                    .OrderBy(p => p.StockQuantity).Take(8).ToListAsync(),
                RecentOrders = await _context.Orders.AsNoTracking()
                    .OrderByDescending(o => o.CreatedAt).Take(8).ToListAsync()
            };
        }

        public async Task<List<Order>> GetOrdersAsync(OrderStatus? status)
        {
            var q = _context.Orders.AsNoTracking().Include(o => o.Items).AsQueryable();
            if (status.HasValue) q = q.Where(o => o.Status == status);
            return await q.OrderByDescending(o => o.CreatedAt).Take(200).ToListAsync();
        }

        public async Task<Order?> GetOrderAsync(int id)
        {
            return await _context.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Events).AsSplitQuery()
                .FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task<StatusChangeResult> ChangeStatusAsync(int orderId, OrderStatus newStatus, string? courier, string? trackingNumber, string? note, string trackUrl)
        {
            var order = await _context.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == orderId);
            if (order == null)
                return new StatusChangeResult { Error = "Order not found." };

            if (!NextStatuses(order.Status).Contains(newStatus))
                return new StatusChangeResult { Error = $"An order that is {order.Status} cannot move to {newStatus}." };

            await using var tx = await _context.Database.BeginTransactionAsync();

            // A cancelled order puts its parts back on the shelf
            if (newStatus == OrderStatus.Cancelled)
            {
                foreach (var item in order.Items)
                {
                    var qty = item.Quantity;
                    await _context.Products.Where(p => p.Id == item.ProductId)
                        .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity + qty));
                }
            }

            courier = Clean(courier, 60);
            trackingNumber = Clean(trackingNumber, 60);
            note = Clean(note, 300);

            if (newStatus == OrderStatus.Shipped)
            {
                order.Courier = courier;
                order.TrackingNumber = trackingNumber;
            }

            order.Status = newStatus;
            order.UpdatedAt = DateTime.UtcNow;
            _context.OrderStatusEvents.Add(new OrderStatusEvent
            {
                OrderId = order.Id,
                Status = newStatus,
                Note = note,
                CreatedAt = order.UpdatedAt.Value
            });
            if (newStatus == OrderStatus.Delivered)
                order.PaymentStatus = PaymentStatus.Paid; // cash collected on delivery

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            // Saved first: an email problem never undoes the status change
            var (subject, body) = OrderEmailBuilder.BuildStatusEmail(order, note, trackUrl);
            var sent = await _email.SendAsync(order.CustomerEmail, subject, body);
            if (!sent)
                _logger.LogWarning("Status email for {Order} was not sent", order.OrderNumber);

            return new StatusChangeResult { Success = true, EmailSent = sent };
        }

        private static string? Clean(string? value, int max)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            value = value.Trim();
            return value.Length > max ? value[..max] : value;
        }

        public async Task<List<Product>> GetProductsAsync(string? q)
        {
            var query = _context.Products.AsNoTracking().Include(p => p.Category).Include(p => p.Brand).AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(p => p.NameEn.Contains(q) || p.Sku.Contains(q) || p.NameAr.Contains(q));
            return await query.OrderBy(p => p.Category!.NameEn).ThenBy(p => p.NameEn).Take(500).ToListAsync();
        }

        public async Task<bool> UpdateProductAsync(int id, decimal price, decimal? oldPrice, int stock, bool isActive, bool isFeatured)
        {
            if (price < 0 || stock < 0) return false;
            if (oldPrice is 0) oldPrice = null;
            if (oldPrice != null && oldPrice <= price) return false;
            var p = await _context.Products.FindAsync(id);
            if (p == null) return false;
            p.Price = price;
            p.OldPrice = oldPrice;
            p.StockQuantity = stock;
            p.IsActive = isActive;
            p.IsFeatured = isFeatured;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
