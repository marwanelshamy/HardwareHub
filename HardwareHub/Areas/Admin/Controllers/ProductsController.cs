using HardwareHub.Data.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HardwareHub.Areas.Admin.Controllers
{
    [Area("Admin"), Authorize(Roles = "Admin")]
    public class ProductsController : Controller
    {
        private readonly IAdminService _admin;
        public ProductsController(IAdminService admin) => _admin = admin;

        public async Task<IActionResult> Index(string? q)
        {
            ViewBag.Q = q;
            return View(await _admin.GetProductsAsync(q));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int id, decimal price, decimal? oldPrice, int stock, bool isActive, bool isFeatured, string? q)
        {
            var ok = await _admin.UpdateProductAsync(id, price, oldPrice, stock, isActive, isFeatured);
            TempData[ok ? "AdminSuccess" : "AdminError"] = ok ? "Product saved." : "Price and stock must be zero or more, and the old price must be above the price (or empty for no discount).";
            return RedirectToAction(nameof(Index), new { q });
        }
    }
}
