using HardwareHub.Data.Services;
using Microsoft.AspNetCore.Mvc;

namespace HardwareHub.Controllers
{
    public class ProductsController : Controller
    {
        private readonly IProductService _service;

        public ProductsController(IProductService service)
        {
            _service = service;
        }

        // GET /Products?category=sensors&q=dht&brandId=3&inStock=true&sort=price-asc&page=2
        public async Task<IActionResult> Index([FromQuery] CatalogQuery query)
        {
            var page = await _service.SearchAsync(query);
            return View(page);
        }

        // GET /p/{slug} (and the old /Products/Details/5 link, which redirects)
        [Route("p/{slug}")]
        public async Task<IActionResult> Item(string slug)
        {
            var product = await _service.GetBySlugAsync(slug);
            if (product == null || !product.IsActive)
                return NotFound();

            ViewBag.Related = await _service.GetRelatedAsync(product, 4);
            return View("Details", product);
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await _service.GetByIdAsync(id);
            if (product == null)
                return NotFound();
            return RedirectToActionPermanent(nameof(Item), new { slug = product.Slug });
        }
    }
}
