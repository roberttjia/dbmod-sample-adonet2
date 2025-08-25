using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using System.Text;
using adonet2.Models;

namespace adonet2.DataAccess
{
    public enum DatabaseType
    {
        SqlServer,
        PostgreSQL
    }

    public interface ISqlBuilder
    {
        string BuildInsertSql<T>() where T : BaseEntity;
        string BuildUpdateSql<T>() where T : BaseEntity;
        string BuildSelectByIdSql<T>() where T : BaseEntity;
        string BuildDeleteByIdSql<T>() where T : BaseEntity;
    }

    public class SqlServerBuilder : ISqlBuilder
    {
        private static readonly ConcurrentDictionary<Type, string> _insertCache = new();
        private static readonly ConcurrentDictionary<Type, string> _updateCache = new();
        private static readonly ConcurrentDictionary<Type, string> _selectCache = new();
        private static readonly ConcurrentDictionary<Type, string> _deleteCache = new();

        public string BuildInsertSql<T>() where T : BaseEntity
        {
            return _insertCache.GetOrAdd(typeof(T), type =>
            {
                var tableName = GetTableName<T>();
                var properties = GetProperties<T>();
                var columns = properties.Where(p => !IsIdentity(p)).Select(GetColumnName);
                var parameters = properties.Where(p => !IsIdentity(p)).Select(p => "@" + p.Name);
                
                return $"INSERT INTO [{tableName}] ([{string.Join("], [", columns)}]) VALUES ({string.Join(", ", parameters)}); SELECT CAST(SCOPE_IDENTITY() AS INT)";
            });
        }

        public string BuildUpdateSql<T>() where T : BaseEntity
        {
            return _updateCache.GetOrAdd(typeof(T), type =>
            {
                var tableName = GetTableName<T>();
                var properties = GetProperties<T>();
                var keyProperty = properties.First(p => IsKey(p));
                var updateColumns = properties.Where(p => !IsKey(p) && !IsIdentity(p))
                    .Select(p => $"[{GetColumnName(p)}] = @{p.Name}");
                
                return $"UPDATE [{tableName}] SET {string.Join(", ", updateColumns)} WHERE [{GetColumnName(keyProperty)}] = @{keyProperty.Name}";
            });
        }

        public string BuildSelectByIdSql<T>() where T : BaseEntity
        {
            return _selectCache.GetOrAdd(typeof(T), type =>
            {
                var tableName = GetTableName<T>();
                var properties = GetProperties<T>();
                var keyProperty = properties.First(p => IsKey(p));
                var columns = properties.Select(p => $"[{GetColumnName(p)}]");
                
                return $"SELECT {string.Join(", ", columns)} FROM [{tableName}] WHERE [{GetColumnName(keyProperty)}] = @{keyProperty.Name}";
            });
        }

        public string BuildDeleteByIdSql<T>() where T : BaseEntity
        {
            return _deleteCache.GetOrAdd(typeof(T), type =>
            {
                var tableName = GetTableName<T>();
                var keyProperty = GetProperties<T>().First(p => IsKey(p));
                
                return $"DELETE FROM [{tableName}] WHERE [{GetColumnName(keyProperty)}] = @{keyProperty.Name}";
            });
        }

        private string GetTableName<T>()
        {
            var tableAttr = typeof(T).GetCustomAttribute<TableAttribute>();
            return tableAttr?.Name ?? typeof(T).Name;
        }

        private PropertyInfo[] GetProperties<T>()
        {
            return typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite && p.DeclaringType != typeof(BaseEntity))
                .ToArray();
        }

        private string GetColumnName(PropertyInfo property)
        {
            var columnAttr = property.GetCustomAttribute<ColumnAttribute>();
            return columnAttr?.Name ?? property.Name;
        }

        private bool IsKey(PropertyInfo property)
        {
            return property.GetCustomAttribute<System.ComponentModel.DataAnnotations.KeyAttribute>() != null;
        }

        private bool IsIdentity(PropertyInfo property)
        {
            var dbGenAttr = property.GetCustomAttribute<DatabaseGeneratedAttribute>();
            return dbGenAttr?.DatabaseGeneratedOption == DatabaseGeneratedOption.Identity;
        }
    }
}
