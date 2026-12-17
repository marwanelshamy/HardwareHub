using HardwareHub.Data.Services;
using HardwareHub.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HardwareHub.Areas.Admin.Controllers
{
    [Area("Admin"), Authorize(Roles = "Admin")]
    public class OrdersController : Controller
    {
        private readonly IAdminService _admin;
        public OrdersController(IAdminService admin) => _admin = admin;

        public async Task<IActionResult> Index(OrderStatus? status)
        {
            ViewBag.Status = status;
            return View(await _admin.GetOrdersAsync(status));
        }

        public async Task<IActionResult> Details(int id)
        {
            var order = await _admin.GetOrderAsync(id);
            return order == null ? NotFound() : View(order);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(int id, OrderStatus status, string? courier, string? trackingNumber, string? note)
        {
            var order = await _admin.GetOrderAsync(id);
            if (order == null) return NotFound();
            var trackUrl = $"{Request.Scheme}://{Request.Host}/Orders/Track?number={Uri.EscapeDataString(order.OrderNumber)}";
            var result = await _admin.ChangeStatusAsync(id, status, courier, trackingNumber, note, trackUrl);
            if (!result.Success)
                TempData["AdminError"] = result.Error;
            else
                TempData["AdminSuccess"] = result.EmailSent
                    ? $"Order marked {status}. An email is on its way to the customer."
                    : $"Order marked {status}. The email could not be sent; check the mail settings.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
