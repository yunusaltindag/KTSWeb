using System.Linq.Expressions;

namespace KTSWeb.Data
{
	public interface IRepository<T>
	{
		Task<IEnumerable<T>> GetAllAsync();
		Task<T> GetByIdAsync(int id);
		Task<int> InsertAsync(T entity);
		Task<bool> UpdateAsync(T entity);
		Task<bool> DeleteAsync(int id);

		Task<T> GetByConditionAsync(Expression<Func<T, bool>> condition);
		Task<IEnumerable<T>> GetByConditionsAsync(Expression<Func<T, bool>> condition);

	}

}
