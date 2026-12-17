using HardwareHub.Data;
using HardwareHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace HardwareHub.ViewComponents
{
    // The row of part families under the header. Categories rarely change, so they are
    // read once and cached: the header adds no database work to each page.
    public class CategoryRailViewComponent : ViewComponent
    {
        private readonly AppDbContext _db;
        private readonly IMemoryCache _cache;

        public CategoryRailViewComponent(AppDbContext db, IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
        }

        public record RailItem(string Slug, string NameEn, string NameAr, string Designator, List<string> ChildSlugs);

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var items = await _cache.GetOrCreateAsync("category-rail", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
                var all = await _db.Categories.AsNoTracking().ToListAsync();
                return all.Where(c => c.ParentCategoryId == null)
                    .OrderBy(c => c.SortOrder).ThenBy(c => c.NameEn)
                    .Select(c => new RailItem(c.Slug, c.NameEn, c.NameAr, c.Designator,
                        all.Where(x => x.ParentCategoryId == c.Id).Select(x => x.Slug).ToList()))
                    .ToList();
            }) ?? new List<RailItem>();

            var current = Request.Query["category"].ToString();
            ViewBag.Active = items.FirstOrDefault(i => i.Slug == current || i.ChildSlugs.Contains(current))?.Slug;
            return View(items);
        }
    }
}
