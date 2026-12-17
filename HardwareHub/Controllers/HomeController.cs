using HardwareHub.Data.Services;
using HardwareHub.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace HardwareHub.Controllers
{
    public class HomeViewModel
    {
        public List<(Category Category, int Count)> Families { get; set; } = new();
        public List<Product> Featured { get; set; } = new();
        public int TotalParts { get; set; }
    }

    public class HomeController : Controller
    {
        private readonly IProductService _products;
        public HomeController(IProductService products) => _products = products;

        public async Task<IActionResult> Index()
        {
            var families = await _products.GetTopCategoriesAsync();
            return View(new HomeViewModel
            {
                Families = families,
                Featured = await _products.GetFeaturedAsync(12),
                TotalParts = families.Sum(f => f.Count)
            });
        }

        public IActionResult Privacy() => View();

        [Route("/not-found")]
        public IActionResult NotFoundPage()
        {
            Response.StatusCode = 404;
            return View("NotFound");
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
