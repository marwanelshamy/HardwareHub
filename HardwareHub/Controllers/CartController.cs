using System.Security.Claims;
using HardwareHub.Data.Services;
using HardwareHub.Helpers;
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
            var message = ok
                ? Lang.T("Added to your cart.", "اتضاف للسلة.")
                : Lang.T("Could not add this part. There isn't enough stock.", "مش هينفع نضيف القطعة دي. الكمية المتاحة مش كفاية.");

            // fetch() from the product cards: answer with JSON so the page can update in place
            if (Request.Headers["X-Requested-With"] == "fetch")
            {
                var updated = await _cartService.GetCartAsync(cart.UserId, cart.GuestToken);
                return Json(new { ok, message, count = updated?.Items.Sum(i => i.Quantity) ?? 0 });
            }

            TempData[ok ? "CartSuccess" : "CartError"] = message;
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
                TempData["CartError"] = Lang.T("Not enough stock for that quantity.", "الكمية دي مش متاحة في المخزن.");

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
                    Secure = Request.IsHttps,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(30)
                });
            }

            return await _cartService.GetOrCreateCartAsync(null, token);
        }
    }
}