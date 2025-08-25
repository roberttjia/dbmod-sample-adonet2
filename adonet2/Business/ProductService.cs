using adonet2.DataAccess;
using adonet2.Models;
using Microsoft.Data.SqlClient;
using Dapper;

namespace adonet2.Business
{
    public class ProductService
    {
        private readonly IRepository<Product> _productRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly string _connectionString;

        public ProductService(IRepository<Product> productRepository, IRepository<Category> categoryRepository, string connectionString)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _connectionString = connectionString;
        }

        public async Task<Product> CreateProductAsync(string name, decimal price, int categoryId)
        {
            var product = new Product { Name = name, Price = price, CategoryId = categoryId };
            await _productRepository.InsertAsync(product);
            return product;
        }

        public async Task<Product?> GetProductAsync(int id)
        {
            return await _productRepository.GetByIdAsync(id);
        }

        public async Task<IEnumerable<Product>> GetProductsByCategoryAsync(int categoryId)
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = "SELECT * FROM [Products] WHERE [CategoryId] = @CategoryId";
            return await connection.QueryAsync<Product>(sql, new { CategoryId = categoryId });
        }

        public async Task<IEnumerable<dynamic>> GetProductsWithCategoryAsync()
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = @"SELECT p.[Id], p.[ProductName] as Name, p.[Price], c.[CategoryName] as CategoryName 
                       FROM [Products] p 
                       INNER JOIN [Categories] c ON p.[CategoryId] = c.[Id]";
            return await connection.QueryAsync(sql);
        }

        public async Task UpdateProductPriceAsync(int productId, decimal newPrice)
        {
            var product = await _productRepository.GetByIdAsync(productId);
            if (product != null)
            {
                product.Price = newPrice; // This triggers change tracking
                await _productRepository.UpdateAsync(product);
            }
        }

        public async Task<int> BulkUpdatePricesAsync(Dictionary<int, decimal> priceUpdates)
        {
            using var scope = new TransactionScope(_connectionString);
            try
            {
                int totalUpdated = 0;
                foreach (var update in priceUpdates)
                {
                    var sql = "UPDATE [Products] SET [Price] = @Price WHERE [Id] = @Id";
                    var result = await scope.Connection.ExecuteAsync(sql, 
                        new { Id = update.Key, Price = update.Value }, scope.Transaction);
                    totalUpdated += result;
                }
                scope.Commit();
                return totalUpdated;
            }
            catch
            {
                throw;
            }
        }

        public async Task<IEnumerable<Product>> SearchProductsAsync(string searchTerm, decimal? minPrice = null, decimal? maxPrice = null)
        {
            using var connection = new SqlConnection(_connectionString);
            var conditions = new List<string>();
            var parameters = new DynamicParameters();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                conditions.Add("[ProductName] LIKE @SearchTerm");
                parameters.Add("SearchTerm", $"%{searchTerm}%");
            }

            if (minPrice.HasValue)
            {
                conditions.Add("[Price] >= @MinPrice");
                parameters.Add("MinPrice", minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                conditions.Add("[Price] <= @MaxPrice");
                parameters.Add("MaxPrice", maxPrice.Value);
            }

            var whereClause = conditions.Any() ? "WHERE " + string.Join(" AND ", conditions) : "";
            var sql = $"SELECT * FROM [Products] {whereClause}";

            return await connection.QueryAsync<Product>(sql, parameters);
        }
    }
}
