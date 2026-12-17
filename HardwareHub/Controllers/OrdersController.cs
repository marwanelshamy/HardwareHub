using System.Security.Claims;
using HardwareHub.Data.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HardwareHub.Controllers
{
    public class OrdersController : Controller
    {
        private readonly IOrderService _orders;

        public OrdersController(IOrderService orders)
        {
            _orders = orders;
        }

        // GET /Orders — the signed-in customer's orders
        [Authorize]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            return View(await _orders.GetUserOrdersAsync(userId));
        }

        // GET /Orders/Track?number=HH-2026-000001 — shows the lookup form
        [HttpGet]
        public IActionResult Track(string? number)
        {
            ViewBag.Number = number;
            return View(model: null);
        }

        // POST /Orders/Track — the email must match too, so order numbers alone cannot be used to browse orders.
        // POST keeps the customer's email out of URLs and server logs.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Track(string? number, string? email)
        {
            ViewBag.Number = number;
            ViewBag.Email = email;
            if (string.IsNullOrWhiteSpace(number) || string.IsNullOrWhiteSpace(email))
                return View(model: null);

            var order = await _orders.GetByOrderNumberAsync(number.Trim());
            if (order == null || !string.Equals(order.CustomerEmail, email.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.NotFound = true;
                return View(model: null);
            }
            return View(order);
        }
    }
}
