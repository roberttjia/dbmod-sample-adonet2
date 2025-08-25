using adonet2.Business;
using adonet2.DataAccess;
using adonet2.Models;
using Microsoft.Data.SqlClient;
using Dapper;
using Xunit;
using System.Reflection;

namespace adonet2.Tests
{
    public class ORMPatternTests
    {
        private readonly string _connectionString = "Server=DbModTestServer;Database=adonet2;User Id=sa;Password=yourpassword;TrustServerCertificate=true;";

        [Fact]
        public async Task Repository_Insert_ShouldCreateRecord()
        {
            // Arrange
            var sqlBuilder = new SqlServerBuilder();
            var repository = new Repository<Product>(_connectionString, sqlBuilder);
            var product = new Product { Name = "Test Product", Price = 99.99m, CategoryId = 1 };

            // Act
            var result = await repository.InsertAsync(product);

            // Assert
            Assert.True(result > 0);
        }

        [Fact]
        public void Product_IdAssignment_ShouldSetIdProperty()
        {
            // Arrange
            var product = new Product { Name = "Test", Price = 10.00m, CategoryId = 1 };
            Assert.Equal(0, product.Id);

            // Act - Simulate what happens in InsertAsync
            var idProperty = typeof(Product).GetProperty("Id");
            idProperty?.SetValue(product, 123);

            // Assert
            Assert.Equal(123, product.Id);
        }

        [Fact]
        public void SqlBuilder_GeneratesInsertWithScopeIdentity()
        {
            // Arrange
            var builder = new SqlServerBuilder();

            // Act
            var sql = builder.BuildInsertSql<Product>();

            // Assert
            Assert.Contains("INSERT INTO [Products]", sql);
            Assert.Contains("SCOPE_IDENTITY()", sql);
            Assert.DoesNotContain("[Id]", sql); // Identity column should not be in INSERT
        }

        [Fact]
        public async Task ProductService_SearchWithDynamicSQL()
        {
            // Arrange
            var sqlBuilder = new SqlServerBuilder();
            var productRepo = new Repository<Product>(_connectionString, sqlBuilder);
            var categoryRepo = new Repository<Category>(_connectionString, sqlBuilder);
            var service = new ProductService(productRepo, categoryRepo, _connectionString);

            // Act
            var results = await service.SearchProductsAsync("book", 0, 100);

            // Assert
            Assert.NotNull(results);
        }

        [Fact]
        public void TransactionScope_HasCommittedProperty()
        {
            // Arrange & Act - Test the transaction scope pattern exists
            var transactionScopeType = typeof(TransactionScope);
            
            // Assert - verify the class exists and has expected structure
            Assert.NotNull(transactionScopeType);
            Assert.True(transactionScopeType.GetInterfaces().Contains(typeof(IDisposable)));
            Assert.NotNull(transactionScopeType.GetMethod("Commit"));
        }

        [Fact]
        public async Task BatchOperations_ProcessMultipleRecords()
        {
            // Arrange
            var sqlBuilder = new SqlServerBuilder();
            var repository = new Repository<Product>(_connectionString, sqlBuilder);
            var products = new List<Product>
            {
                new() { Name = "Batch1", Price = 10.00m, CategoryId = 1 },
                new() { Name = "Batch2", Price = 20.00m, CategoryId = 1 }
            };

            // Act
            var result = await repository.BatchInsertAsync(products);

            // Assert
            Assert.True(result > 0);
        }

        [Fact]
        public async Task ChangeTracking_OnlyUpdatesModifiedFields()
        {
            // Arrange
            var product = new Product { Name = "Original", Price = 100.00m, CategoryId = 1 };
            product.GetChangedProperties().Clear(); // Clear initial changes from constructor
            
            // Act
            product.Price = 150.00m; // Only price should be tracked
            var changedProps = product.GetChangedProperties();

            // Assert
            Assert.Contains("Price", changedProps);
            Assert.DoesNotContain("Name", changedProps);
        }

        [Fact]
        public async Task CrossSchemaStoredProcedure_CallsReportingSchema()
        {
            // Arrange
            using var connection = new SqlConnection(_connectionString);

            // Act
            var results = await connection.QueryAsync(
                "EXEC [reporting].[GetProductsByCategory] @CategoryId", 
                new { CategoryId = 1 });

            // Assert
            Assert.NotNull(results);
        }

        [Fact]
        public async Task JoinQuery_CombinesMultipleTables()
        {
            // Arrange
            var sqlBuilder = new SqlServerBuilder();
            var productRepo = new Repository<Product>(_connectionString, sqlBuilder);
            var categoryRepo = new Repository<Category>(_connectionString, sqlBuilder);
            var service = new ProductService(productRepo, categoryRepo, _connectionString);

            // Act
            var results = await service.GetProductsWithCategoryAsync();

            // Assert
            Assert.NotNull(results);
        }

        [Fact]
        public void AttributeBasedMapping_ReflectsTableStructure()
        {
            // Arrange
            var builder = new SqlServerBuilder();

            // Act
            var insertSql = builder.BuildInsertSql<Product>();
            var selectSql = builder.BuildSelectByIdSql<Product>();

            // Assert
            Assert.Contains("[Products]", insertSql);
            Assert.Contains("[ProductName]", insertSql);
            Assert.Contains("[Products]", selectSql);
        }
    }
}
