using HardwareHub.Models;

namespace HardwareHub.Data.Services
{
    public class CatalogQuery
    {
        public string? Category { get; set; }   // category slug (parent includes its children)
        public int? BrandId { get; set; }
        public string? Q { get; set; }
        public bool InStock { get; set; }
        public bool Deals { get; set; }
        public string Sort { get; set; } = "featured"; // featured | price-asc | price-desc | newest | name
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 24;
    }

    public class CatalogPage
    {
        public List<Product> Items { get; set; } = new();
        public int Total { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int Pages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
        public Category? Category { get; set; }
        public List<Category> Categories { get; set; } = new();
        public List<Brand> Brands { get; set; } = new();
        public CatalogQuery Query { get; set; } = new();
    }

    public interface IProductService
    {
        Task<List<Product>> GetAllAsync();
        Task<Product?> GetByIdAsync(int id);
        Task<Product?> GetBySlugAsync(string slug);
        Task<CatalogPage> SearchAsync(CatalogQuery query);
        Task<List<Product>> GetDealsAsync(int count);
        Task<List<Product>> GetFeaturedAsync(int count);
        Task<List<Product>> GetRelatedAsync(Product product, int count);
        Task<List<(Category Category, int Count)>> GetTopCategoriesAsync();
        Task AddAsync(Product product);
        Task UpdateAsync(Product product);
        Task<bool> DeleteAsync(int id);
    }
}
