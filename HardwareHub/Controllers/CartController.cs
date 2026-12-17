using System.Security.Claims;
using HardwareHub.Data.Services;
using HardwareHub.Models;
using Microsoft.AspNetCore.Mvc;

namespace HardwareHub.Controllers
{
    public class CartController : Controller
    {
        private const string GuestCookieName = "cart_token";
        private readonly ICartService _cartService;

        public CartController(ICartService cartService)
        {
            _cartService = cartService;
        }

        // GET: /Cart
        public async Task<IActionResult> Index()
        {
            var cart = await _cartService.GetCartAsync(GetUserId(), GetGuestToken());
            return View(cart ?? new Cart());
        }

        // POST: /Cart/Add
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1)
        {
            var cart = await GetOrCreateCartAsync();

            var ok = await _cartService.AddItemAsync(cart.Id, productId, quantity);
            TempData[ok ? "CartSuccess" : "CartError"] = ok
                ? "Added to cart."
                : "Could not add this product. It may be out of stock.";

            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Update
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int productId, int quantity)
        {
            var cart = await _cartService.GetCartAsync(GetUserId(), GetGuestToken());
            if (cart == null)
                return RedirectToAction(nameof(Index));

            var ok = await _cartService.UpdateQuantityAsync(cart.Id, productId, quantity);
            if (!ok)
                TempData["CartError"] = "Not enough stock for that quantity.";

            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int productId)
        {
            var cart = await _cartService.GetCartAsync(GetUserId(), GetGuestToken());
            if (cart != null)
                await _cartService.RemoveItemAsync(cart.Id, productId);

            return RedirectToAction(nameof(Index));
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

        private async Task<Cart> GetOrCreateCartAsync()
        {
            var userId = GetUserId();
            if (userId != null)
                return await _cartService.GetOrCreateCartAsync(userId, null);

            var token = GetGuestToken();
            if (string.IsNullOrEmpty(token))
            {
                token = Guid.NewGuid().ToString("N");
                Response.Cookies.Append(GuestCookieName, token, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(30)
                });
            }

            return await _cartService.GetOrCreateCartAsync(null, token);
        }
    }
}