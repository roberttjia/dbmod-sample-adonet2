using adonet2.Business;
using adonet2.DataAccess;
using adonet2.Models;

namespace adonet2
{
    internal class Program
    {
        private static readonly string ConnectionString = "Server=DbModTestServer;Database=adonet2;User Id=sa;Password=yourpassword;TrustServerCertificate=true;";

        static async Task Main(string[] args)
        {
            Console.WriteLine("Aix.ORM Pattern Demo");

            var sqlBuilder = new SqlServerBuilder();
            var productRepo = new Repository<Product>(ConnectionString, sqlBuilder);
            var categoryRepo = new Repository<Category>(ConnectionString, sqlBuilder);
            var productService = new ProductService(productRepo, categoryRepo, ConnectionString);

            try
            {
                // Demonstrate ORM patterns
                await DemonstrateORMPatterns(productService);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
        }

        private static async Task DemonstrateORMPatterns(ProductService productService)
        {
            Console.WriteLine("1. Creating new product with change tracking...");
            var newProduct = await productService.CreateProductAsync("Gaming Keyboard", 79.99m, 1);
            Console.WriteLine($"Created product: {newProduct.Name}");

            Console.WriteLine("\n2. Updating product price (partial update)...");
            await productService.UpdateProductPriceAsync(1, 899.99m);
            Console.WriteLine("Price updated using change tracking");

            Console.WriteLine("\n3. Searching products with dynamic SQL...");
            var searchResults = await productService.SearchProductsAsync("book", 0, 100);
            foreach (var product in searchResults)
            {
                Console.WriteLine($"Found: {product.Name} - ${product.Price}");
            }

            Console.WriteLine("\n4. Getting products with JOIN...");
            var productsWithCategory = await productService.GetProductsWithCategoryAsync();
            foreach (var item in productsWithCategory)
            {
                Console.WriteLine($"{item.Name} in {item.CategoryName} - ${item.Price}");
            }

            Console.WriteLine("\n5. Bulk price update with transaction...");
            var priceUpdates = new Dictionary<int, decimal> { { 1, 999.99m }, { 2, 34.99m } };
            var updated = await productService.BulkUpdatePricesAsync(priceUpdates);
            Console.WriteLine($"Updated {updated} products");
        }
    }
}
