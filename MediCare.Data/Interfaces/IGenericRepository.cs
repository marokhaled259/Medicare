
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Linq.Expressions;

namespace MediCare.Data.Interfaces
{
    public interface IGenericRepository<T> where T : class
    {
        // Get By ID
        Task<T?> GetByIdAsync(int id);

        // Get All
        Task<IEnumerable<T>> GetAllAsync();

        // Find By Condition
        Task<IEnumerable<T>> FindAsync(
            Expression<Func<T, bool>> predicate);

        // Get First Matching Entity
        Task<T?> FirstOrDefaultAsync(
            Expression<Func<T, bool>> predicate);

        // Check If Entity Exists
        Task<bool> AnyAsync(
            Expression<Func<T, bool>> predicate);

        // Count Entities
        Task<int> CountAsync(
            Expression<Func<T, bool>>? predicate = null);

        // Add Entity
        Task AddAsync(T entity);

        // Add Multiple Entities
        Task AddRangeAsync(IEnumerable<T> entities);

        // Update Entity
        void Update(T entity);

        // Delete Entity
        void Remove(T entity);

        // Delete Multiple Entities
        void RemoveRange(IEnumerable<T> entities);
        IQueryable<T> Query();
    }
}
