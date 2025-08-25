using Microsoft.Data.SqlClient;
using System.Data;
using Dapper;
using adonet2.Models;

namespace adonet2.DataAccess
{
    public interface IRepository<T> where T : BaseEntity
    {
        Task<int> InsertAsync(T entity);
        Task<int> UpdateAsync(T entity);
        Task<T?> GetByIdAsync(int id);
        Task<int> DeleteAsync(int id);
        Task<IEnumerable<T>> GetAllAsync();
        Task<int> BatchInsertAsync(IEnumerable<T> entities);
        Task<int> BatchUpdateAsync(IEnumerable<T> entities);
    }

    public class Repository<T> : IRepository<T> where T : BaseEntity
    {
        private readonly string _connectionString;
        private readonly ISqlBuilder _sqlBuilder;

        public Repository(string connectionString, ISqlBuilder sqlBuilder)
        {
            _connectionString = connectionString;
            _sqlBuilder = sqlBuilder;
        }

        public async Task<int> InsertAsync(T entity)
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = _sqlBuilder.BuildInsertSql<T>();
            var id = await connection.QuerySingleAsync<int>(sql, entity);
            
            // Set the ID back to the entity
            var idProperty = typeof(T).GetProperty("Id");
            if (idProperty != null && idProperty.CanWrite)
            {
                idProperty.SetValue(entity, id);
            }
            
            return 1;
        }

        public async Task<int> UpdateAsync(T entity)
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = entity.FullUpdate ? 
                _sqlBuilder.BuildUpdateSql<T>() : 
                BuildPartialUpdateSql(entity);
            return await connection.ExecuteAsync(sql, entity);
        }

        public async Task<T?> GetByIdAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = _sqlBuilder.BuildSelectByIdSql<T>();
            return await connection.QueryFirstOrDefaultAsync<T>(sql, new { Id = id });
        }

        public async Task<int> DeleteAsync(int id)
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = _sqlBuilder.BuildDeleteByIdSql<T>();
            return await connection.ExecuteAsync(sql, new { Id = id });
        }

        public async Task<IEnumerable<T>> GetAllAsync()
        {
            using var connection = new SqlConnection(_connectionString);
            var tableName = typeof(T).Name;
            var sql = $"SELECT * FROM [{tableName}]";
            return await connection.QueryAsync<T>(sql);
        }

        public async Task<int> BatchInsertAsync(IEnumerable<T> entities)
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = _sqlBuilder.BuildInsertSql<T>();
            return await connection.ExecuteAsync(sql, entities);
        }

        public async Task<int> BatchUpdateAsync(IEnumerable<T> entities)
        {
            using var connection = new SqlConnection(_connectionString);
            var sql = _sqlBuilder.BuildUpdateSql<T>();
            return await connection.ExecuteAsync(sql, entities);
        }

        private string BuildPartialUpdateSql(T entity)
        {
            var changedProps = entity.GetChangedProperties();
            if (!changedProps.Any()) return string.Empty;

            var tableName = typeof(T).Name;
            var setClauses = changedProps.Where(p => p != "Id").Select(p => $"[{p}] = @{p}");
            return $"UPDATE [{tableName}] SET {string.Join(", ", setClauses)} WHERE [Id] = @Id";
        }
    }

    public class TransactionScope : IDisposable
    {
        private readonly SqlConnection _connection;
        private readonly SqlTransaction _transaction;
        private bool _committed = false;

        public TransactionScope(string connectionString)
        {
            _connection = new SqlConnection(connectionString);
            _connection.Open();
            _transaction = _connection.BeginTransaction();
        }

        public SqlConnection Connection => _connection;
        public SqlTransaction Transaction => _transaction;

        public void Commit()
        {
            _transaction.Commit();
            _committed = true;
        }

        public void Dispose()
        {
            if (!_committed)
                _transaction.Rollback();
            _transaction.Dispose();
            _connection.Dispose();
        }
    }
}
