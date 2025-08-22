// Data/Repository.cs - Navigation Property'leri filtrelenmiş versiyon
using Dapper;
using Microsoft.Data.Sqlite;
using System.Linq.Expressions;
using System.Reflection;
using System.ComponentModel.DataAnnotations.Schema;

namespace KTSWeb.Data
{
	public class Repository<T> : IRepository<T> where T : class
	{
		private readonly string _connectionString;
		private readonly string _tableName;

		public Repository(string connectionString)
		{
			_connectionString = connectionString;
			_tableName = typeof(T).Name;
		}

		public async Task<IEnumerable<T>> GetAllAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<T>($"SELECT * FROM {_tableName}");
		}

		public async Task<T> GetByIdAsync(int id)
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryFirstOrDefaultAsync<T>(
				$"SELECT * FROM {_tableName} WHERE Id = @Id", new { Id = id });
		}

		public async Task<int> InsertAsync(T entity)
		{
			var properties = GetInsertableProperties();
			var columnNames = string.Join(", ", properties.Select(p => p.Name));
			var parameterNames = string.Join(", ", properties.Select(p => "@" + p.Name));

			var sql = $"INSERT INTO {_tableName} ({columnNames}) VALUES ({parameterNames}); SELECT last_insert_rowid();";

			using var connection = new SqliteConnection(_connectionString);
			return await connection.QuerySingleAsync<int>(sql, entity);
		}

		public async Task<bool> UpdateAsync(T entity)
		{
			var properties = GetUpdatableProperties();
			var setClause = string.Join(", ", properties.Select(p => $"{p.Name} = @{p.Name}"));
			var sql = $"UPDATE {_tableName} SET {setClause} WHERE Id = @Id";

			using var connection = new SqliteConnection(_connectionString);
			var rowsAffected = await connection.ExecuteAsync(sql, entity);
			return rowsAffected > 0;
		}

		public async Task<bool> DeleteAsync(int id)
		{
			using var connection = new SqliteConnection(_connectionString);
			var rowsAffected = await connection.ExecuteAsync(
				$"DELETE FROM {_tableName} WHERE Id = @Id", new { Id = id });
			return rowsAffected > 0;
		}

		public async Task<T> GetByConditionAsync(Expression<Func<T, bool>> condition)
		{
			var all = await GetAllAsync();
			return all.AsQueryable().FirstOrDefault(condition);
		}

		public async Task<IEnumerable<T>> GetByConditionsAsync(Expression<Func<T, bool>> condition)
		{
			var all = await GetAllAsync();
			return all.AsQueryable().Where(condition);
		}

		#region Private Helper Methods

		private IEnumerable<PropertyInfo> GetInsertableProperties()
		{
			return typeof(T).GetProperties()
				.Where(p => p.Name != "Id" && // Id alanını dahil etme (auto-increment)
						   p.CanWrite &&
						   !IsNavigationProperty(p) &&
						   !IsNotMapped(p));
		}

		private IEnumerable<PropertyInfo> GetUpdatableProperties()
		{
			return typeof(T).GetProperties()
				.Where(p => p.Name != "Id" && // Id güncellenmesin
						   p.CanWrite &&
						   !IsNavigationProperty(p) &&
						   !IsNotMapped(p));
		}

		private static bool IsNavigationProperty(PropertyInfo property)
		{
			// Virtual property'ler genellikle navigation property'dir
			if (IsVirtualProperty(property))
				return true;

			// Collection property'ler navigation property'dir
			if (IsCollectionProperty(property))
				return true;

			// ForeignKey attribute'u olan property'ler hariç, 
			// başka entity tipindeki property'ler navigation property'dir
			var propertyType = property.PropertyType;

			// Nullable type'ları unwrap et
			if (Nullable.GetUnderlyingType(propertyType) != null)
				propertyType = Nullable.GetUnderlyingType(propertyType);

			// Primitive type'lar, string, DateTime, Guid vb. değilse ve
			// enum değilse navigation property olabilir
			if (!propertyType.IsPrimitive &&
				propertyType != typeof(string) &&
				propertyType != typeof(DateTime) &&
				propertyType != typeof(decimal) &&
				propertyType != typeof(Guid) &&
				!propertyType.IsEnum)
			{
				return true;
			}

			return false;
		}

		private static bool IsVirtualProperty(PropertyInfo property)
		{
			return property.GetGetMethod()?.IsVirtual == true &&
				   !property.GetGetMethod().IsFinal;
		}

		private static bool IsCollectionProperty(PropertyInfo property)
		{
			return property.PropertyType != typeof(string) &&
				   typeof(System.Collections.IEnumerable).IsAssignableFrom(property.PropertyType);
		}

		private static bool IsNotMapped(PropertyInfo property)
		{
			return property.GetCustomAttribute<NotMappedAttribute>() != null;
		}

		#endregion
	}
}