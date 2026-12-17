using HardwareHub.Models;
using Microsoft.EntityFrameworkCore;

namespace HardwareHub.Data.Services
{
    public class ProductService : IProductService
    {
        private readonly AppDbContext _context;

        public ProductService(AppDbContext context)
        {
            _context = context;
        }

        private IQueryable<Product> WithDetails() => _context.Products
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Include(p => p.Images);

        public async Task<List<Product>> GetAllAsync()
        {
            return await WithDetails().AsNoTracking().OrderBy(p => p.NameEn).ToListAsync();
        }

        public async Task<Product?> GetByIdAsync(int id)
        {
            return await WithDetails().FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Product?> GetBySlugAsync(string slug)
        {
            return await WithDetails().AsNoTracking().FirstOrDefaultAsync(p => p.Slug == slug);
        }

        public async Task<CatalogPage> SearchAsync(CatalogQuery q)
        {
            if (q.Page < 1) q.Page = 1;
            if (q.PageSize is < 1 or > 96) q.PageSize = 24;

            var categories = await _context.Categories.AsNoTracking()
                .OrderBy(c => c.SortOrder).ThenBy(c => c.NameEn).ToListAsync();

            var query = _context.Products.AsNoTracking()
                .Where(p => p.IsActive);

            Category? category = null;
            if (!string.IsNullOrWhiteSpace(q.Category))
            {
                category = categories.FirstOrDefault(c => c.Slug == q.Category);
                if (category != null)
                {
                    var ids = categories.Where(c => c.ParentCategoryId == category.Id)
                        .Select(c => c.Id).Append(category.Id).ToList();
                    query = query.Where(p => ids.Contains(p.CategoryId));
                }
            }

            if (q.BrandId.HasValue)
                query = query.Where(p => p.BrandId == q.BrandId);

            if (!string.IsNullOrWhiteSpace(q.Q))
            {
                var term = q.Q.Trim();
                query = query.Where(p => p.NameEn.Contains(term) || p.NameAr.Contains(term)
                    || p.Sku.Contains(term) || (p.DescriptionEn != null && p.DescriptionEn.Contains(term)));
            }

            if (q.InStock)
                query = query.Where(p => p.StockQuantity > 0);

            if (q.Deals)
                query = query.Where(p => p.OldPrice != null && p.OldPrice > p.Price);

            query = q.Sort switch
            {
                "price-asc" => query.OrderBy(p => p.Price),
                "price-desc" => query.OrderByDescending(p => p.Price),
                "newest" => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
                "name" => query.OrderBy(p => p.NameEn),
                _ => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.StockQuantity > 0).ThenBy(p => p.NameEn)
            };

            var total = await query.CountAsync();
            var pageIds = await query.Select(p => p.Id).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync();
            var items = await LoadInOrderAsync(pageIds);

            return new CatalogPage
            {
                Items = items,
                Total = total,
                Page = q.Page,
                PageSize = q.PageSize,
                Category = category,
                Categories = categories,
                Brands = await _context.Brands.AsNoTracking().OrderBy(b => b.Name).ToListAsync(),
                Query = q
            };
        }

        public async Task<List<Product>> GetFeaturedAsync(int count)
        {
            var ids = await _context.Products
                .Where(p => p.IsActive && p.IsFeatured)
                .OrderBy(p => p.Id).Select(p => p.Id).Take(count).ToListAsync();
            return await LoadInOrderAsync(ids);
        }

        // Biggest discount first, parts in stock before the rest
        public async Task<List<Product>> GetDealsAsync(int count)
        {
            var ids = await _context.Products
                .Where(p => p.IsActive && p.OldPrice != null && p.OldPrice > p.Price)
                .OrderByDescending(p => p.StockQuantity > 0)
                .ThenByDescending(p => (p.OldPrice!.Value - p.Price) / p.OldPrice!.Value)
                .Select(p => p.Id).Take(count).ToListAsync();
            return await LoadInOrderAsync(ids);
        }

        public async Task<List<Product>> GetRelatedAsync(Product product, int count)
        {
            var ids = await _context.Products
                .Where(p => p.IsActive && p.CategoryId == product.CategoryId && p.Id != product.Id)
                .OrderByDescending(p => p.IsFeatured).ThenBy(p => p.Id).Select(p => p.Id).Take(count).ToListAsync();
            return await LoadInOrderAsync(ids);
        }

        // Sorting whole rows (long description and spec text included) makes SQL Server reserve
        // memory for every row it sorts. So the sort and paging run on ids only, and just the
        // chosen rows are loaded, by key, then put back in the sorted order.
        private async Task<List<Product>> LoadInOrderAsync(List<int> ids)
        {
            if (ids.Count == 0) return new List<Product>();
            var rows = await _context.Products.AsNoTracking()
                .Include(p => p.Category).Include(p => p.Brand)
                .Where(p => ids.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);
            return ids.Where(rows.ContainsKey).Select(id => rows[id]).ToList();
        }

        // Top-level categories with how many active parts they hold (children included)
        public async Task<List<(Category Category, int Count)>> GetTopCategoriesAsync()
        {
            var categories = await _context.Categories.AsNoTracking().ToListAsync();
            var counts = await _context.Products.Where(p => p.IsActive)
                .GroupBy(p => p.CategoryId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            return categories.Where(c => c.ParentCategoryId == null)
                .OrderBy(c => c.SortOrder).ThenBy(c => c.NameEn)
                .Select(c =>
                {
                    var ids = categories.Where(x => x.ParentCategoryId == c.Id).Select(x => x.Id).Append(c.Id);
                    return (c, ids.Sum(id => counts.GetValueOrDefault(id)));
                })
                .ToList();
        }

        public async Task AddAsync(Product product)
        {
            await _context.Products.AddAsync(product);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Product product)
        {
            _context.Products.Update(product);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return false;

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
