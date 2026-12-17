using HardwareHub.Models;
using HardwareHub.ViewModels;

namespace HardwareHub.Data.Services
{
    public class PlaceOrderResult
    {
        public bool Success { get; set; }
        public Order? Order { get; set; }
        public string? Error { get; set; }
    }

    public interface IOrderService
    {
        // Turns a cart into an order: checks stock, deducts it, saves, clears the cart
        Task<PlaceOrderResult> PlaceOrderAsync(
            int cartId, string? userId, string language, CheckoutViewModel model);

        Task<Order?> GetByOrderNumberAsync(string orderNumber);

        Task<List<Order>> GetUserOrdersAsync(string userId);
    }
}