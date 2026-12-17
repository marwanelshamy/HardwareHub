using System.Security.Claims;
using HardwareHub.Data;
using HardwareHub.Data.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using HardwareHub.Helpers;
using HardwareHub.Models;
using Microsoft.AspNetCore.Mvc;

namespace HardwareHub.Controllers
{
    public class CartController : Controller
    {
        private const string GuestCookieName = "cart_token";
        private readonly ICartService _cartService;
        private readonly AppDbContext _db;
        private readonly IMemoryCache _cache;

        public CartController(ICartService cartService, AppDbContext db, IMemoryCache cache)
        {
            _cartService = cartService;
            _db = db;
            _cache = cache;
        }

        // GET: /Cart/Box  (the parts box drawer's contents)
        public async Task<IActionResult> Box()
        {
            var cart = await _cartService.GetCartAsync(GetUserId(), GetGuestToken());
            return PartialView("_Box", cart ?? new Cart());
        }

        // GET: /Cart/List  (paste a parts list; ?l= pre-fills it, e.g. from a shared WhatsApp link)
        [HttpGet]
        public IActionResult List(string? l)
        {
            ViewBag.Text = l ?? "";
            return View(model: null);
        }

        // POST: /Cart/List  (read the list and show what each line matched)
        [HttpPost, ActionName("List")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReadList(string text)
        {
            ViewBag.Text = text ?? "";
            if (string.IsNullOrWhiteSpace(text)) return View("List", null);
            var lines = PartsListMatcher.Match(text, await CatalogForMatchingAsync());
            return View("List", lines);
        }

        // POST: /Cart/AddList  (put every chosen line in the box)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddList(int[] productId, int[] quantity)
        {
            var cart = await GetOrCreateCartAsync();
            int added = 0, failed = 0;
            for (var i = 0; i < productId.Length && i < quantity.Length; i++)
            {
                if (productId[i] <= 0 || quantity[i] <= 0) continue;
                if (await _cartService.AddItemAsync(cart.Id, productId[i], Math.Min(quantity[i], 999))) added++;
                else failed++;
            }
            TempData["CartSuccess"] = Lang.T($"{added} items from your list are in the box.", $"اتحط {added} صنف من قايمتك في البوكس.");
            if (failed > 0)
                TempData["CartError"] = Lang.T($"{failed} could not be added: not enough stock.", $"{failed} مش متاحين بالكمية دي في المخزن.");
            return RedirectToAction(nameof(Index));
        }

        private async Task<List<PartsListMatcher.Part>> CatalogForMatchingAsync()
        {
            return await _cache.GetOrCreateAsync("parts-for-matching", async e =>
            {
                e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
                return await _db.Products.AsNoTracking().Where(p => p.IsActive)
                    .Select(p => new PartsListMatcher.Part(p.Id, p.NameEn, p.NameAr, p.Sku, p.Slug, p.Category!.Slug, p.Price, p.StockQuantity, p.IsFeatured))
                    .ToListAsync();
            }) ?? new();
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