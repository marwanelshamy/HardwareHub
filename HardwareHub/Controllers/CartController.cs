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
                return Json(new { ok, message, count = Count(updated), sum = Lang.Money(Total(updated)) });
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
            var error = Lang.T("Not enough stock for that quantity.", "الكمية دي مش متاحة في المخزن.");

            if (IsFetch) return await CartJson(ok, ok ? null : error, productId);

            if (!ok) TempData["CartError"] = error;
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

            if (IsFetch) return await CartJson(true, null, productId);
            return RedirectToAction(nameof(Index));
        }

        // ---------- helpers ----------

        private bool IsFetch => Request.Headers["X-Requested-With"] == "fetch";

        private static int Count(Cart? cart) => cart?.Items.Sum(i => i.Quantity) ?? 0;
        private static decimal Total(Cart? cart) => cart?.Items.Sum(i => i.Quantity * (i.Product?.Price ?? 0)) ?? 0;

        // The cart page updates in place: send back the line and the totals, already formatted
        private async Task<IActionResult> CartJson(bool ok, string? message, int productId)
        {
            var cart = await _cartService.GetCartAsync(GetUserId(), GetGuestToken());
            var line = cart?.Items.FirstOrDefault(i => i.ProductId == productId);
            var count = Count(cart);
            return Json(new
            {
                ok,
                message,
                quantity = line?.Quantity ?? 0,
                line = line == null ? null : Lang.Money(line.Quantity * (line.Product?.Price ?? 0)),
                count,
                total = Lang.Money(Total(cart)),
                summary = Lang.T($"{count} parts", $"{count} قطعة")
            });
        }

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
                    // No expiry: a browser-session cookie, so a guest's cart starts empty
                    // the next time they open the browser
                });
                Response.Cookies.Append("cart_s", "1", new CookieOptions { HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Lax });
            }

            return await _cartService.GetOrCreateCartAsync(null, token);
        }
    }
}