using System.Globalization;
using System.Security.Claims;
using HardwareHub.Data.Services;
using HardwareHub.Helpers;
using HardwareHub.Models;
using HardwareHub.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace HardwareHub.Controllers
{
    public class CheckoutController : Controller
    {
        private const string GuestCookieName = "cart_token";

        private readonly ICartService _cartService;
        private readonly IOrderService _orderService;
        private readonly IEmailService _emailService;

        public CheckoutController(
            ICartService cartService,
            IOrderService orderService,
            IEmailService emailService)
        {
            _cartService = cartService;
            _orderService = orderService;
            _emailService = emailService;
        }

        // GET: /Checkout
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var cart = await _cartService.GetCartAsync(GetUserId(), GetGuestToken());
            if (cart == null || !cart.Items.Any())
                return RedirectToAction("Index", "Cart");

            ViewBag.Cart = cart;

            // Prefill the email for logged-in users
            var model = new CheckoutViewModel
            {
                CustomerEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty
            };
            return View(model);
        }

        // POST: /Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CheckoutViewModel model)
        {
            var cart = await _cartService.GetCartAsync(GetUserId(), GetGuestToken());
            if (cart == null || !cart.Items.Any())
                return RedirectToAction("Index", "Cart");

            if (!ModelState.IsValid)
            {
                ViewBag.Cart = cart;
                return View(model);
            }

            var result = await _orderService.PlaceOrderAsync(
                cart.Id, GetUserId(), GetLanguage(), model);

            if (!result.Success || result.Order == null)
            {
                TempData["CartError"] = result.Error ?? "Could not place your order.";
                return RedirectToAction("Index", "Cart");
            }

            var order = result.Order;

            // The order is already saved. Emails never throw, so a mail problem cannot undo it.
            var trackUrl = $"{Request.Scheme}://{Request.Host}/Orders/Track?number={Uri.EscapeDataString(order.OrderNumber)}";
            var (customerSubject, customerBody) = OrderEmailBuilder.BuildCustomerEmail(order, trackUrl);
            await _emailService.SendAsync(order.CustomerEmail, customerSubject, customerBody);

            var (adminSubject, adminBody) = OrderEmailBuilder.BuildAdminEmail(order);
            await _emailService.SendToAdminAsync(adminSubject, adminBody);

            TempData["OrderNumber"] = order.OrderNumber;
            TempData["OrderTotal"] = order.TotalPrice.ToString("N2");
            TempData["OrderEmail"] = order.CustomerEmail;

            return RedirectToAction(nameof(Success));
        }

        // GET: /Checkout/Success
        public IActionResult Success()
        {
            // Peek keeps the values, so refreshing the page does not lose them
            var orderNumber = TempData.Peek("OrderNumber") as string;
            if (orderNumber == null)
                return RedirectToAction("Index", "Home");

            ViewBag.OrderNumber = orderNumber;
            ViewBag.OrderTotal = TempData.Peek("OrderTotal") as string;
            ViewBag.OrderEmail = TempData.Peek("OrderEmail") as string;
            return View();
        }

        // ---------- helpers ----------

        private string? GetUserId()
        {
            return User.Identity?.IsAuthenticated == true
                ? User.FindFirstValue(ClaimTypes.NameIdentifier)
                : null;
        }

        private string? GetGuestToken()
        {
            return Request.Cookies[GuestCookieName];
        }

        // "ar" or "en": decides the language of the confirmation email
        private static string GetLanguage()
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar" ? "ar" : "en";
        }
    }
}